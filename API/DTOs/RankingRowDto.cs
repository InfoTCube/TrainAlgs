namespace API.DTOs;
public class RankingRowDto
{
    /// <summary>People with equal points share a place.</summary>
    public int Place { get; set; }
    public string? Username { get; set; }
    public int Points { get; set; }
    /// <summary>Best result by name tag, only for tasks the user submitted to.</summary>
    public Dictionary<string, int>? TaskPoints { get; set; }
}
