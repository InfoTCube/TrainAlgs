using System.ComponentModel.DataAnnotations.Schema;

namespace API.Entities;
[Table("Solutions")]
public class Solution
{
    /// <summary>Status of a solution the judge hasn't answered for yet.</summary>
    public const string Pending = "Waiting for the results";

    public const string CompilationError = "Compilation error"; // same in JudgeAPI/Judge.cs
    /// <summary>What a participant sees instead of the real status until the competition ends.</summary>
    public const string ExamplesPassed = "Examples passed";
    public const string ExamplesFailed = "Examples failed";

    public int Id { get; set; }
    public string? Code { get; set; }
    public string? Language { get; set; }
    public string? Status { get; set; }
    public string? ErrorMessage { get; set; }
    public int Points { get; set; }
    public AlgTask? Task { get; set; }
    public int TaskId { get; set; }
    public AppUser? Author { get; set; }
    public int AuthorId { get; set; }
    /// <summary>Set when it was sent by a participant while the competition ran. Such solutions make the ranking.</summary>
    public Competition? Competition { get; set; }
    public int? CompetitionId { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public ICollection<TestGroupSolution>? TestGroups { get; set; }
}