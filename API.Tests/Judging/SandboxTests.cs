using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using JudgeAPI;
using JudgeAPI.DTOs;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace API.Tests.Judging;

/// <summary>Skipped locally when the sandbox image isn't built; always runs in CI.</summary>
public sealed class SandboxFactAttribute : FactAttribute
{
    private static readonly bool Available = Environment.GetEnvironmentVariable("CI") != null || ImageExists();

    public SandboxFactAttribute()
    {
        if (!Available) Skip = "Run: docker build -t trainalgs-runner JudgeAPI/Runner";
    }

    private static bool ImageExists()
    {
        try
        {
            using var docker = Process.Start(new ProcessStartInfo("docker", "image inspect trainalgs-runner")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;
            docker.StandardOutput.ReadToEnd();
            docker.WaitForExit();
            return docker.ExitCode == 0;
        }
        catch { return false; }
    }
}

public class SandboxTests
{
    private static readonly Judge Judge = new(new Sandbox(new ConfigurationBuilder().Build()));

    private static Task<SolutionDto> Run(string language, string code, string input = "", string output = "", int timeLimit = 2000, int tests = 1, Judge? judge = null) =>
        (judge ?? Judge).JudgeAsync(new AlgTaskDto
        {
            SolutionId = 7,
            Language = language,
            Code = code,
            TimeLimit = timeLimit,
            MemoryLimit = 64,
            TestGroups = [new TestGroupDto { Number = 0, Points = 100, Tests = Enumerable.Range(1, tests)
                .Select(n => new TestDto { Number = n, Input = input, Output = output }).ToList() }]
        }, CancellationToken.None);

    private static async Task<string?> Verdict(string language, string code, string input = "", string output = "", int timeLimit = 2000) =>
        (await Run(language, code, input, output, timeLimit)).TestGroups!.Single().Tests!.Single().Status;

    [SandboxFact]
    public async Task CorrectCpp_GetsPointsTimeAndMemory()
    {
        var result = await Run("C++", "#include <iostream>\nint main(){int a,b;std::cin>>a>>b;std::cout<<a+b;}", "1 2", "3\r\n");
        result.SolutionId.Should().Be(7);
        result.Points.Should().Be(100);
        result.Status.Should().Be("Accepted");
        result.TestGroups!.Single().Tests!.Single().Memory.Should().BeInRange(1, 64);
    }

    [SandboxFact]
    public async Task CorrectPython_Passes() =>
        (await Verdict("PYTHON", "a, b = map(int, input().split())\nprint(a + b + int(input()))", "1 2\n3", "6")).Should().Be("Ok");

    [SandboxFact]
    public async Task CorrectCSharp_Passes() =>
        (await Verdict("C#", "var n = Console.ReadLine()!.Split().Select(int.Parse); Console.WriteLine(n.Sum() + 0.5);", "1 2", "3.5")).Should().Be("Ok");

    [SandboxFact]
    public async Task CSharpCompilationError_ReportsLine()
    {
        var result = await Run("C#", "class P { static int Main() => x; }");
        result.Status.Should().Be("Compilation error");
        result.ErrorMessage.Should().StartWith("(1,32): error CS0103");
    }

    [SandboxFact]
    public async Task CSharpException_IsRuntimeError() =>
        (await Verdict("C#", "throw new Exception();")).Should().Be("Runtime error");

    [SandboxFact]
    public async Task CSharpMemoryBomb_IsStopped() =>
        (await Verdict("C#", "var l = new List<byte[]>(); while (true) { var b = new byte[1 << 20]; Array.Fill(b, (byte)1); l.Add(b); }", timeLimit: 5000))
            .Should().Be("Memory limit exceeded");

    [SandboxFact]
    public async Task WrongAnswer_ScoresNothing()
    {
        var result = await Run("PYTHON", "print(4)", "", "3");
        result.Points.Should().Be(0);
        result.TestGroups!.Single().Tests!.Single().Error.Should().Be("0.1: received: '4', expected: '3'");
    }

    [SandboxFact]
    public async Task Run_ShowsOutputAndErrors()
    {
        var run = await Judge.RunAsync(new RunJobDto
        {
            RunId = "x", UserId = 5, Language = "PYTHON", Code = "print(input()[::-1], flush=True)\n1/0", Input = "abc", TimeLimit = 2000, MemoryLimit = 64
        }, CancellationToken.None);

        run.Should().BeEquivalentTo(new { RunId = "x", UserId = 5, Status = "Runtime error" });
        run.Output.Should().StartWith("cba\n").And.Contain("ZeroDivisionError");
        (await Judge.RunAsync(new RunJobDto { Language = "C++", Code = "x" }, CancellationToken.None)).Status.Should().Be("Compilation error");
    }

    [SandboxFact]
    public async Task CompilationError_ReportsLine()
    {
        var result = await Run("C++", "int main(){ return x; }");
        result.Status.Should().Be("Compilation error");
        result.ErrorMessage.Should().Contain("1:20: error");
    }

    [SandboxFact]
    public async Task Crash_IsRuntimeError() =>
        (await Verdict("C++", "int main(){ __builtin_trap(); }")).Should().Be("Runtime error");

    [SandboxFact]
    public async Task CorrectOutputButTooSlow_IsNotAccepted() =>
        (await Verdict("PYTHON", "print(3, flush=True)\nwhile True: pass", "", "3", 500)).Should().Be("Time limit exceeded");

    [SandboxFact]
    public async Task MemoryBomb_IsStopped() =>
        (await Verdict("C++", "#include <cstdlib>\n#include <cstring>\nint main(){for(;;){void*p=malloc(1<<20);memset(p,1,1<<20);asm volatile(\"\"::\"r\"(p):\"memory\");}}"))
            .Should().Be("Memory limit exceeded");

    [SandboxFact]
    public async Task ForkBomb_IsStopped() =>
        (await Verdict("C++", "#include <unistd.h>\nint main(){for(;;)fork();}", timeLimit: 500)).Should().NotBe("Ok");

    [SandboxFact]
    public async Task EndlessOutput_IsStopped() =>
        (await Verdict("PYTHON", "while True: print('x'*100000)", timeLimit: 500)).Should().Be("Time limit exceeded");

    [SandboxFact]
    public async Task Network_IsUnreachable() =>
        (await Verdict("PYTHON", "import socket\ntry:\n socket.create_connection(('1.1.1.1',53),1)\n print('open')\nexcept OSError: print('closed')", "", "closed"))
            .Should().Be("Ok");

    [SandboxFact]
    public async Task Filesystem_IsReadOnlyAndUnprivileged() =>
        (await Verdict("PYTHON", "import os\ntry:\n open('/work/x','w')\n print('writable')\nexcept OSError: print(os.getuid())", "", "65534")).Should().Be("Ok");

    [SandboxFact]
    public async Task Tests_RunInParallel()
    {
        // Sleeping needs no CPU, so four at once is fair on any machine. One after another would take at least 12 s.
        var config = new ConfigurationBuilder().AddInMemoryCollection([new("MaxParallelRuns", "4")]).Build();
        var clock = Stopwatch.StartNew();
        var result = await Run("PYTHON", "import time\ntime.sleep(3)\nprint(1)", "", "1", timeLimit: 5000, tests: 4, judge: new Judge(new Sandbox(config)));
        result.Points.Should().Be(100);
        clock.Elapsed.TotalSeconds.Should().BeLessThan(9);
    }

    [Theory]
    [InlineData("Accepted", "Wrong answer", "Ok", "Ok")] // failed examples don't matter
    [InlineData("Partially accepted", "Ok", "Ok", "Wrong answer")]
    [InlineData("Time limit exceeded", "Ok", "Time limit exceeded", "Wrong answer")]
    [InlineData("Runtime error", "Runtime error")]
    public void Summarize_PicksOneVerdict(string expected, params string[] verdicts) =>
        Judge.Summarize(verdicts.Select((verdict, i) => new TestGroupSolutionDto
        {
            Number = i, Points = i > 0 && verdict == "Ok" ? 50 : 0, Tests = [new TestSolutionDto { Status = verdict }]
        }).ToList()).Should().Be(expected);

    [Theory]
    [InlineData(0, true, 100, 10, "Ok")]
    [InlineData(1, true, 100, 10, "Runtime error")]
    [InlineData(0, false, 0, 0, "Runtime error")] // the program tampered with the measurements
    [InlineData(137, true, 1000, 10, "Time limit exceeded")]
    [InlineData(137, true, 100, 64, "Memory limit exceeded")]
    [InlineData(0, true, 100, 65, "Memory limit exceeded")]
    public void Classify_PicksVerdict(int exitCode, bool measured, int timeMs, int memoryMb, string expected) =>
        Sandbox.Classify(exitCode, measured, timeMs, memoryMb, 1000, 64).Should().Be(expected);
}
