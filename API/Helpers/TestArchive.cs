using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using API.DTOs;

namespace API.Helpers;

/// <summary>
/// Reads tests from a ZIP with pairs like sum0.in and sum0.out. The number is the group, 0 means examples.
/// Further tests of a group have letters or a second number: sum1a.in, sum1b.in or 1.1.in, 1.2.in.
/// </summary>
public static partial class TestArchive
{
    private const int MaxBytes = 10_000_000;
    private const int MaxTests = 200;

    [GeneratedRegex(@"(?:(?<group>\d+)[._-](?<test>\d+)|(?<group>\d+)(?<test>[a-z]*))$", RegexOptions.IgnoreCase)]
    private static partial Regex Name();

    /// <exception cref="InvalidDataException">The message says what is wrong with the file.</exception>
    public static List<NewTestGroupDto> Read(Stream zip)
    {
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read);
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var left = MaxBytes;
        foreach (var entry in archive.Entries.Where(e => Path.GetExtension(e.Name).ToLower() is ".in" or ".out"))
        {
            if (files.Count >= 2 * MaxTests) throw new InvalidDataException($"The ZIP can have at most {MaxTests} tests");
            if (!files.TryAdd(entry.Name, ReadText(entry, ref left))) throw new InvalidDataException($"There are two files named {entry.Name}");
        }

        var tests = new List<(int Group, string Test, NewTestDto Dto)>();
        foreach (var (name, input) in files.Where(f => f.Key.EndsWith(".in", StringComparison.OrdinalIgnoreCase)))
        {
            var stem = Path.GetFileNameWithoutExtension(name);
            var match = Name().Match(stem);
            if (!match.Success || !int.TryParse(match.Groups["group"].Value, out var group))
                throw new InvalidDataException($"The name of {name} should end with a group number, like sum1a.in");
            if (!files.TryGetValue(stem + ".out", out var output)) throw new InvalidDataException($"{stem}.out is missing");
            // Polish olympiads call additional examples 1ocen, 2ocen...
            var isExample = match.Groups["test"].Value.Equals("ocen", StringComparison.OrdinalIgnoreCase);
            tests.Add((isExample ? 0 : group, isExample ? stem : match.Groups["test"].Value.ToLower(), new NewTestDto { Input = input, Output = output }));
        }
        if (tests.All(t => t.Group != 0)) throw new InvalidDataException("The ZIP needs an example test in group 0, like sum0.in and sum0.out");
        if (tests.All(t => t.Group == 0)) throw new InvalidDataException("The ZIP needs a scored test, like sum1.in and sum1.out");

        var groups = tests.GroupBy(t => t.Group).OrderBy(g => g.Key).Select((g, number) => new NewTestGroupDto
        {
            Number = number,
            // By length first, so that 10 comes after 9 and aa after z
            Tests = g.OrderBy(t => t.Test.Length).ThenBy(t => t.Test, StringComparer.Ordinal)
                .Select((t, i) => { t.Dto.Number = i + 1; return t.Dto; }).ToList()
        }).ToList();

        // 100 points split evenly, the last groups get what is left over
        var scored = groups.Count - 1;
        foreach (var group in groups.Skip(1)) group.Points = 100 * group.Number / scored - 100 * (group.Number - 1) / scored;
        return groups;
    }

    // Counts what really comes out, as the size written in a ZIP can lie.
    private static string ReadText(ZipArchiveEntry entry, ref int left)
    {
        using var stream = entry.Open();
        using var text = new MemoryStream();
        var buffer = new byte[81920];
        for (int read; (read = stream.Read(buffer)) > 0;)
        {
            if ((left -= read) < 0) throw new InvalidDataException("The unpacked tests can have at most 10 MB");
            text.Write(buffer, 0, read);
        }
        return Encoding.UTF8.GetString(text.ToArray()).TrimStart('\uFEFF').ReplaceLineEndings("\n");
    }
}
