namespace API.DTOs;
public class TaskDto
{
    public string? Name { get; set; }
    public string? NameTag { get; set; }
    public string? Content { get; set; }
    /// <summary>Empty while its competition runs, as they are hints.</summary>
    public List<string> Tags { get; set; } = [];
    public int TimeLimit { get; set; }
    public int MemoryLimit { get; set; }
    public string? AuthorUsername { get; set; }
    /// <summary>The competition that is running now, if the task belongs to one.</summary>
    public int? CompetitionId { get; set; }
    public string? CompetitionName { get; set; }
    public int? SubmissionsLeft { get; set; }
    public TestGroupDto? ExampleTestGroup { get; set; }
}