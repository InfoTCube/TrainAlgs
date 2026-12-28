namespace API.Entities;

/// <summary>What one competition did to somebody's rating. The latest one holds their current rating.</summary>
public class RatingChange
{
    public int Id { get; set; }
    public AppUser? User { get; set; }
    public int UserId { get; set; }
    public Competition? Competition { get; set; }
    public int CompetitionId { get; set; }
    /// <summary>After the competition.</summary>
    public int Rating { get; set; }
    public int Change { get; set; }
}
