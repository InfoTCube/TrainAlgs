namespace API.Entities;

/// <summary>Task of the day. Days are in the server's local time, like the dates of solutions.</summary>
public class DailyTask
{
    public int Id { get; set; }
    /// <summary>Unique, so two people asking at once can't pick two tasks.</summary>
    public DateOnly Date { get; set; }
    public AlgTask? Task { get; set; }
    public int TaskId { get; set; }
}
