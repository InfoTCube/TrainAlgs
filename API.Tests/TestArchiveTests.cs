using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using API.Helpers;
using FluentAssertions;
using Xunit;

namespace API.Tests;

public class TestArchiveTests
{
    private static MemoryStream Zip(params string[] names)
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var name in names)
                using (var writer = new StreamWriter(archive.CreateEntry(name).Open())) writer.Write(name + "\r\n");
        stream.Position = 0;
        return stream;
    }

    private static string[] Pairs(params string[] names) => names.SelectMany(n => new[] { n + ".in", n + ".out" }).ToArray();

    [Fact]
    public void Read_GroupsAndOrdersTests()
    {
        var groups = TestArchive.Read(Zip([.. Pairs("in/sum2", "sum1b", "sum1a", "sum0", "sum1ocen", "sum3"), "readme.txt"]));

        groups.Select(g => (g.Number, g.Points)).Should().Equal((0, 0), (1, 33), (2, 33), (3, 34));
        groups[0].Tests!.Select(t => t.Input).Should().Equal("sum0.in\n", "sum1ocen.in\n");
        groups[1].Tests!.Select(t => (t.Number, t.Input, t.Output)).Should().Equal((1, "sum1a.in\n", "sum1a.out\n"), (2, "sum1b.in\n", "sum1b.out\n"));
    }

    [Fact]
    public void Read_KnowsNumberedTests() =>
        TestArchive.Read(Zip(Pairs("0.1", "1.10", "1.9")))[1].Tests!.Select(t => t.Input).Should().Equal("1.9.in\n", "1.10.in\n");

    [Theory]
    [InlineData("sum1.out is missing", "sum0.in", "sum0.out", "sum1.in")]
    [InlineData("*example test*", "sum1.in", "sum1.out")]
    [InlineData("*scored test*", "sum0.in", "sum0.out")]
    [InlineData("*group number*", "sum.in", "sum.out")]
    [InlineData("There are two files*", "a/0.in", "b/0.in")]
    public void Read_ExplainsWhatIsWrong(string message, params string[] names) =>
        ((Action)(() => TestArchive.Read(Zip(names)))).Should().Throw<InvalidDataException>().WithMessage(message);

    [Fact]
    public void Read_StopsAtTooMuchDataAndOtherFiles()
    {
        var bomb = new MemoryStream();
        using (var archive = new ZipArchive(bomb, ZipArchiveMode.Create, leaveOpen: true))
            using (var entry = archive.CreateEntry("0.in").Open()) entry.Write(new byte[11_000_000]);
        ((Action)(() => TestArchive.Read(bomb))).Should().Throw<InvalidDataException>().WithMessage("*at most 10 MB");
        ((Action)(() => TestArchive.Read(new MemoryStream([1, 2, 3])))).Should().Throw<InvalidDataException>();
    }
}
