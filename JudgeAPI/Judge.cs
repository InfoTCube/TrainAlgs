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
    public async Task<SolutionDto> JudgeAsync(AlgTaskDto job, CancellationToken ct)
    {
        var directory = Directory.CreateTempSubdirectory("trainalgs-");
        try
        {
            string[] command;
            if (job.Language == "C++")
            {
                var (binary, errors) = await sandbox.CompileCppAsync(job.Code ?? "", ct);
                if (binary == null)
                    return new SolutionDto
                    {
                        SolutionId = job.SolutionId,
                        Status = "Compilation error",
                        ErrorMessage = Shorten(errors.Replace("<stdin>:", ""), 4000),
                        TestGroups = []
                    };
                await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "main"), binary, ct);
                command = ["/work/main"];
            }
            else if (job.Language == "PYTHON")
            {
                await File.WriteAllTextAsync(Path.Combine(directory.FullName, "main.py"), job.Code, ct);
                command = ["python3", "/work/main.py"];
            }
            else
            {
                throw new NotSupportedException($"Unknown language '{job.Language}'");
            }

            if (!OperatingSystem.IsWindows()) MakeReadable(directory);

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

            bool examplesPassed = groups.Where(g => g.Number == 0).SelectMany(g => g.Tests!).All(t => t.Status == Verdict.Ok);
            return new SolutionDto
            {
                SolutionId = job.SolutionId,
                Status = "Preliminary checking: " + (examplesPassed ? "Ok" : "Error"),
                Points = groups.Sum(g => g.Points),
                TestGroups = groups
            };
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private async Task<TestSolutionDto> RunTestAsync(AlgTaskDto job, TestGroupDto group, TestDto test, string directory, string[] command, CancellationToken ct)
    {
        var input = test.Input ?? "";
        if (job.Language == "PYTHON") input = input.Replace(' ', '\n'); // lets solutions read one value per input()

        var run = await sandbox.RunAsync(directory, command, input,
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
