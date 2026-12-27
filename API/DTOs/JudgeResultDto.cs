namespace API.DTOs;

/// <summary>Received from the judge. Matches JudgeAPI's SolutionDto.</summary>
public class JudgeResultDto
{
    public int SolutionId { get; set; }
    public string? Status { get; set; }
    public string? ErrorMessage { get; set; }
    public int Points { get; set; }
    public ICollection<TestGroupSolutionDto>? TestGroups { get; set; }
}
