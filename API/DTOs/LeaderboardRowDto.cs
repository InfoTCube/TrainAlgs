namespace API.DTOs;
public class LeaderboardRowDto
{
    /// <summary>People with equal ratings share a place.</summary>
    public int Place { get; set; }
    public string? Username { get; set; }
    public int Rating { get; set; }
}
