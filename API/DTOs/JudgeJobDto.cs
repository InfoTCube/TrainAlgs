namespace API.DTOs;

/// <summary>Sent to the judge. Matches JudgeAPI's AlgTaskDto.</summary>
public class JudgeJobDto
{
    public int SolutionId { get; set; }
    public string? Language { get; set; }
    public string? Code { get; set; }
    public int TimeLimit { get; set; }
    public int MemoryLimit { get; set; }
    public ICollection<TestGroupDto>? TestGroups { get; set; }
}
