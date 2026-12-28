using System.Globalization;
using System.Text;
using CliWrap;

namespace JudgeAPI;

public record RunResult(string Status, int TimeMs, int MemoryMb, string Output);

/// <summary>Runs untrusted code in throwaway containers: no network, no capabilities, read-only, capped CPU, memory and processes.</summary>
public class Sandbox(IConfiguration config)
{
    private const int MaxOutputBytes = 16 * 1024 * 1024;
    private const int CompileMemoryMb = 512;
    private const int OverheadMb = 8; // sh, time and timeout share the container's memory with the program
    private static readonly TimeSpan CompileTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StartupAllowance = TimeSpan.FromSeconds(30);

    // $1 = time limit in seconds, the rest is the program. Prints "<seconds> <peak KB>" to stderr.
    private const string RunScript =
        "limit=$1; shift; /usr/bin/time -q -o /tmp/stat -f '%e %M' timeout -s KILL \"$limit\" \"$@\" 2>/dev/null; " +
        "code=$?; tail -n 1 /tmp/stat >&2; exit $code";

    private readonly string _image = config["RunnerImage"] ?? "trainalgs-runner";

    // Shared by all submissions. Half the cores, so parallel tests don't slow each other into the time limit.
    private readonly SemaphoreSlim _slots = new(config.GetValue("MaxParallelRuns", Math.Max(1, Environment.ProcessorCount / 2)));

    /// <summary>Runs a shell script that reads code from stdin and writes the binary to stdout. Returns the binary, or the compiler's errors.</summary>
    public async Task<(byte[]? Binary, string Errors)> CompileAsync(string script, string code, CancellationToken ct)
    {
        try
        {
            var (exitCode, binary, errors) = await RunContainerAsync(CompileMemoryMb, "64m", null, code, CompileTimeout,
                ["sh", "-c", script], ct);
            return exitCode == 0 ? (binary, "") : (null, Encoding.UTF8.GetString(errors));
        }
        catch (TimeoutException)
        {
            return (null, "Compilation took too long");
        }
    }

    /// <summary>Runs <paramref name="command"/> with <paramref name="directory"/> mounted read-only at /work.</summary>
    /// <param name="withErrors">Adds what the program writes to stderr to the output.</param>
    public async Task<RunResult> RunAsync(string directory, string[] command, string input, int timeLimitMs, int memoryLimitMb, CancellationToken ct, bool withErrors = false)
    {
        var limit = (timeLimitMs / 1000.0).ToString(CultureInfo.InvariantCulture);
        var (exitCode, output, stat) = await RunContainerAsync(memoryLimitMb + OverheadMb, "16m", directory, input,
            TimeSpan.FromMilliseconds(timeLimitMs) + StartupAllowance, ["sh", "-c", withErrors ? RunScript.Replace("2>/dev/null", "2>&1") : RunScript, "sh", limit, .. command], ct);

        var parts = Encoding.UTF8.GetString(stat).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        double seconds = 0;
        int peakKb = 0;
        bool measured = parts.Length == 2
            && double.TryParse(parts[0], CultureInfo.InvariantCulture, out seconds)
            && int.TryParse(parts[1], out peakKb);

        int timeMs = (int)Math.Round(seconds * 1000);
        int memoryMb = (peakKb + 1023) / 1024;
        return new RunResult(Classify(exitCode, measured, timeMs, memoryMb, timeLimitMs, memoryLimitMb),
            timeMs, memoryMb, Encoding.UTF8.GetString(output));
    }

    public static string Classify(int exitCode, bool measured, int timeMs, int memoryMb, int timeLimitMs, int memoryLimitMb)
    {
        const int killed = 137; // SIGKILL: from `timeout`, or from the kernel when out of memory
        if (measured && timeMs >= timeLimitMs - 20) return Verdict.TimeLimit; // `time` rounds to 10 ms
        if (exitCode == killed || memoryMb > memoryLimitMb) return Verdict.MemoryLimit;
        return measured && exitCode == 0 ? Verdict.Ok : Verdict.RuntimeError;
    }

    private async Task<(int ExitCode, byte[] Output, byte[] Error)> RunContainerAsync(
        int memoryMb, string tmpSize, string? directory, string input, TimeSpan timeout, string[] command, CancellationToken ct)
    {
        var name = $"trainalgs-{Guid.NewGuid():N}";
        List<string> args =
        [
            "run", "--rm", "-i", "--name", name, "--pull", "never",
            "--network", "none", "--read-only", "--tmpfs", $"/tmp:exec,size={tmpSize}",
            "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--user", "65534:65534",
            "--pids-limit", "64", "--cpus", "1", "--memory", $"{memoryMb}m", "--memory-swap", $"{memoryMb}m",
            "--log-driver", "none"
        ];
        if (directory != null) args.AddRange(["--mount", $"type=bind,source={directory},target=/work,readonly", "--workdir", "/work"]);
        args.Add(_image);
        args.AddRange(command);

        await _slots.WaitAsync(ct);
        try
        {
            using var output = new MemoryStream();
            using var error = new MemoryStream();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeout);
            try
            {
                var result = await Cli.Wrap("docker").WithArguments(args)
                    .WithValidation(CommandResultValidation.None)
                    .WithStandardInputPipe(PipeSource.FromString(input))
                    .WithStandardOutputPipe(Capped(output))
                    .WithStandardErrorPipe(Capped(error))
                    .ExecuteAsync(cts.Token);

                if (result.ExitCode is 125 or 126 or 127 && Encoding.UTF8.GetString(error.ToArray()) is var message && message.Contains("docker"))
                    throw new InvalidOperationException($"Sandbox failed to start: {message}");
                return (result.ExitCode, output.ToArray(), error.ToArray());
            }
            catch (OperationCanceledException)
            {
                // Cancelling only stops the docker client; the container has to be killed by name.
                await Cli.Wrap("docker").WithArguments(["kill", name]).WithValidation(CommandResultValidation.None)
                    .ExecuteAsync(CancellationToken.None); // has to happen even when the judge is shutting down
                ct.ThrowIfCancellationRequested();
                throw new TimeoutException("Sandbox did not finish in time");
            }
        }
        finally
        {
            _slots.Release();
        }
    }

    // Keeps the first MaxOutputBytes and discards the rest, so endless output can't exhaust the judge's memory.
    private static PipeTarget Capped(MemoryStream target) => PipeTarget.Create(async (source, ct) =>
    {
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
            target.Write(buffer, 0, (int)Math.Min(read, MaxOutputBytes - target.Length));
    });
}
