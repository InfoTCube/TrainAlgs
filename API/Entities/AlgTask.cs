using System.ComponentModel.DataAnnotations.Schema;

namespace API.Entities;
[Table("AlgTasks")]
public class AlgTask
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? NameTag { get; set; }
    public string? Content { get; set; }
    public bool Verified { get; set; } = false;
    /// <summary>Why a moderator sent it back. Waiting for the author while set.</summary>
    public string? ReviewComment { get; set; }
    /// <summary>What it is about, see NewTaskDto.AllTags.</summary>
    public List<string> Tags { get; set; } = [];
    public int TimeLimit { get; set; }
    public int MemoryLimit { get; set; }
    public AppUser? Author { get; set; }
    public int AuthorId { get; set; }
    public ICollection<Rating>? Ratings { get; set; }
    public ICollection<TestGroup>? TestGroups { get; set; }
    public ICollection<Solution>? Solutions { get; set; }
    public Competition? Competition { get; set; }
    public int? CompetitionId { get; set; }
}