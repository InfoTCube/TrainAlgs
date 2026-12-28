using System.Text;
using JudgeAPI.DTOs;

namespace JudgeAPI;

public static class Verdict
{
    public const string Ok = "Ok";
    public const string WrongAnswer = "Wrong answer";
    public const string TimeLimit = "Time limit exceeded";
    public const string MemoryLimit = "Memory limit exceeded";
    public const string RuntimeError = "Runtime error";
}

public class Judge(Sandbox sandbox)
{
    private const string CompilationError = "Compilation error"; // same in API/Entities/Solution.cs

    private sealed record Language(string FileName, string[] Command, string? CompileScript = null);

    // Same names in API/DTOs/NewSolutionDto.cs
    private static readonly Dictionary<string, Language> Languages = new()
    {
        ["C++"] = new("main", ["/work/main"], "g++ -O2 -x c++ - -o /tmp/main >&2 && cat /tmp/main"),
        ["C#"] = new("main.dll", ["dotnet", "exec", "--runtimeconfig", "/opt/csharp/runtimeconfig.json", "/work/main.dll"],
            "cat > /tmp/main.cs && dotnet /opt/csharp/csc.dll -nologo -optimize+ -unsafe+ -warn:0 -out:/tmp/main.dll " +
            "@/opt/csharp/references.rsp /opt/csharp/Usings.cs /tmp/main.cs >&2 && cat /tmp/main.dll"),
        ["PYTHON"] = new("main.py", ["python3", "/work/main.py"])
    };

    public async Task<SolutionDto> JudgeAsync(AlgTaskDto job, CancellationToken ct)
    {
        var directory = Directory.CreateTempSubdirectory("trainalgs-");
        try
        {
            var (command, errors) = await PrepareAsync(directory, job.Language, job.Code, ct);
            if (command == null)
                return new SolutionDto { SolutionId = job.SolutionId, Status = CompilationError, ErrorMessage = errors, TestGroups = [] };

            // Every test at once; the sandbox decides how many really run in parallel.
            var groups = await Task.WhenAll((job.TestGroups ?? []).Select(async group =>
            {
                var tests = await Task.WhenAll((group.Tests ?? []).Select(test => RunTestAsync(job, group, test, directory.FullName, command, ct)));
                return new TestGroupSolutionDto
                {
                    Number = group.Number,
                    Points = tests.All(t => t.Status == Verdict.Ok) ? group.Points : 0,
                    Tests = tests
                };
            }));

            return new SolutionDto
            {
                SolutionId = job.SolutionId,
                Status = Summarize(groups),
                Points = groups.Sum(g => g.Points),
                TestGroups = groups
            };
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Runs a program once on the user's own input.</summary>
    public async Task<RunResultDto> RunAsync(RunJobDto job, CancellationToken ct)
    {
        var directory = Directory.CreateTempSubdirectory("trainalgs-");
        try
        {
            var (command, errors) = await PrepareAsync(directory, job.Language, job.Code, ct);
            if (command == null) return new RunResultDto { RunId = job.RunId, UserId = job.UserId, Status = CompilationError, Output = errors };

            var run = await sandbox.RunAsync(directory.FullName, command, job.Input ?? "",
                Math.Clamp(job.TimeLimit, 100, 10_000), Math.Clamp(job.MemoryLimit, 16, 512), ct, withErrors: true);
            return new RunResultDto { RunId = job.RunId, UserId = job.UserId, Status = run.Status, Output = Shorten(run.Output, 10_000), Time = run.TimeMs, Memory = run.MemoryMb };
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Puts the program into the directory. Returns the command that runs it, or the compiler's errors.</summary>
    private async Task<(string[]? Command, string? Errors)> PrepareAsync(DirectoryInfo directory, string? languageName, string? code, CancellationToken ct)
    {
        if (!Languages.TryGetValue(languageName ?? "", out var language))
            throw new NotSupportedException($"Unknown language '{languageName}'");

        var program = Encoding.UTF8.GetBytes(code ?? "");
        if (language.CompileScript != null)
        {
            var (binary, errors) = await sandbox.CompileAsync(language.CompileScript, code ?? "", ct);
            if (binary == null) return (null, Shorten(errors.Replace("<stdin>:", "").Replace("tmp/main.cs", ""), 4000));
            program = binary;
        }
        await File.WriteAllBytesAsync(Path.Combine(directory.FullName, language.FileName), program, ct);

        if (!OperatingSystem.IsWindows()) MakeReadable(directory);
        return (language.Command, null);
    }

    /// <summary>One verdict for the whole solution. Examples count only when there is nothing else.</summary>
    public static string Summarize(IReadOnlyCollection<TestGroupSolutionDto> groups)
    {
        var scored = groups.Any(g => g.Number != 0) ? groups.Where(g => g.Number != 0) : groups;
        var failed = scored.OrderBy(g => g.Number).SelectMany(g => g.Tests!).FirstOrDefault(t => t.Status != Verdict.Ok);
        if (failed == null) return "Accepted";
        return groups.Sum(g => g.Points) > 0 ? "Partially accepted" : failed.Status!;
    }

    private async Task<TestSolutionDto> RunTestAsync(AlgTaskDto job, TestGroupDto group, TestDto test, string directory, string[] command, CancellationToken ct)
    {
        var run = await sandbox.RunAsync(directory, command, test.Input ?? "",
            Math.Clamp(job.TimeLimit, 100, 10_000), Math.Clamp(job.MemoryLimit, 16, 512), ct);

        var result = new TestSolutionDto { Number = test.Number, Time = run.TimeMs, Memory = run.MemoryMb, Status = run.Status };
        var (received, expected) = (Normalize(run.Output), Normalize(test.Output));
        if (run.Status == Verdict.Ok && received != expected)
        {
            result.Status = Verdict.WrongAnswer;
            result.Error = $"{group.Number}.{test.Number}: received: '{Shorten(received, 20)}', expected: '{Shorten(expected, 20)}'";
        }
        return result;
    }

    public static string Normalize(string? text) => (text ?? "").Replace("\r\n", "\n").Trim();

    private static string Shorten(string text, int length) => text.Length > length ? text[..length] + ".." : text;

    // Temp directories are private to the judge's user, but the container runs as nobody.
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    private static void MakeReadable(DirectoryInfo directory)
    {
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
        directory.UnixFileMode = mode;
        foreach (var file in directory.GetFiles()) file.UnixFileMode = mode;
    }
}
