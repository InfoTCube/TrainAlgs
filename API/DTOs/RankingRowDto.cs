namespace API.DTOs;
public class RankingRowDto
{
    /// <summary>People with equal points and penalties share a place.</summary>
    public int Place { get; set; }
    public string? Username { get; set; }
    public int Points { get; set; }
    /// <summary>Minutes. Decides between people with equal points, less is better.</summary>
    public int Penalty { get; set; }
    /// <summary>Null until the ratings are updated, and for people who sent nothing.</summary>
    public int? RatingChange { get; set; }
    /// <summary>Best result by name tag, only for tasks the user submitted to.</summary>
    public Dictionary<string, int>? TaskPoints { get; set; }
}
