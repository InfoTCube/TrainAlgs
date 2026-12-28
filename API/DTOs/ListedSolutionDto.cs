namespace API.DTOs;
public class ListedSolutionDto
{
    public int Id { get; set; }
    public string? Language { get; set; }
    public string? Status { get; set; }
    /// <summary>Null until the competition ends.</summary>
    public int? Points { get; set; }
    public string? AlgTaskTag { get; set; }
    public string? AlgTaskName { get; set; }
    public string? AuthorUsername { get; set; }
    public DateTime Date { get; set; }
}