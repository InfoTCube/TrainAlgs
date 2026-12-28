namespace API.DTOs;
public class MemberDto
{
    public string? Username { get; set; }
    public DateTime Created { get; set; }
    public DateTime LastActive { get; set; }
    public string? Country { get; set; }
    public string? Description { get; set; }
    public bool isModerator { get; set; }
    /// <summary>Oldest first. Empty before the first competition.</summary>
    public List<RatingChangeDto> Ratings { get; set; } = [];
    public GraphChartDto? GraphChart { get; set; }
}