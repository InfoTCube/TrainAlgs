namespace API.Entities;

/// <summary>Dates are in UTC.</summary>
public class Competition
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public ICollection<AlgTask>? Tasks { get; set; }
    public int SubmissionsLimit { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public ICollection<AppUserCompetition>? Participants { get; set; }
    public bool Verified { get; set; } = false;
    /// <summary>Why a moderator sent it back. Waiting for the author while set.</summary>
    public string? ReviewComment { get; set; }
    /// <summary>The ratings of its participants have been updated.</summary>
    public bool Rated { get; set; }
    public AppUser? Organizer { get; set; }
    public int OrganizerId { get; set; }

    public bool HasStarted => StartDate <= DateTime.UtcNow;
    public bool HasEnded => EndDate <= DateTime.UtcNow;
}
