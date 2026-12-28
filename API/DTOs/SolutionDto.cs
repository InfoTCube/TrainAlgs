namespace API.DTOs;
public class SolutionDto
{
    public int Id { get; set; }
    public string? Code { get; set; }
    public string? Language { get; set; }
    public string? Status { get; set; }
    public string? ErrorMessage { get; set; }
    /// <summary>Null, like the scored tests, until the competition ends.</summary>
    public int? Points { get; set; }
    /// <summary>When the hidden results appear.</summary>
    public DateTime? ResultsDate { get; set; }
    public string? AlgTaskTag { get; set; }
    public string? AlgTaskName { get; set; }
    public string? AuthorUsername { get; set; }
    public DateTime Date { get; set; }
    public ICollection<TestGroupSolutionDto>? TestGroups { get; set; }
}
