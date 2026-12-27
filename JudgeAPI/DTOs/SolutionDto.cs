namespace JudgeAPI.DTOs;
public class SolutionDto
{
    public int SolutionId { get; set; }
    public string? Status { get; set; }
    public string? ErrorMessage { get; set; }
    public int Points { get; set; }
    public ICollection<TestGroupSolutionDto>? TestGroups { get; set; }
}