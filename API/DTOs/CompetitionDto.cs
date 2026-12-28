namespace API.DTOs;
public class CompetitionDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    /// <summary>Null while the user may not see them yet.</summary>
    public IEnumerable<TaskDto>? Tasks { get; set; }
    /// <summary>For each task.</summary>
    public int SubmissionsLimit { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? OrganizerUsername { get; set; }
    public int Participants { get; set; }
    public bool Joined { get; set; }
}
