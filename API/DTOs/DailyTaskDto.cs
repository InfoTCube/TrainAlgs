namespace API.DTOs;
public class DailyTaskDto
{
    public string? NameTag { get; set; }
    public string? Name { get; set; }
    public List<string> Tags { get; set; } = [];
    public bool SolvedToday { get; set; }
    /// <summary>Days in a row on which the user solved the task of the day. Today can still be missing.</summary>
    public int Streak { get; set; }
}
