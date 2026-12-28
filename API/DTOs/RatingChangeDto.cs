namespace API.DTOs;
public class RatingChangeDto
{
    public int CompetitionId { get; set; }
    public string? CompetitionName { get; set; }
    public DateTime Date { get; set; }
    public int Rating { get; set; }
    public int Change { get; set; }
}
