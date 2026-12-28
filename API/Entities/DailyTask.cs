using System.ComponentModel.DataAnnotations;

namespace API.Entities;

/// <summary>Task of the day. Days are in the server's local time, like the dates of solutions.</summary>
public class DailyTask
{
    [Key]
    public DateOnly Date { get; set; }
    public AlgTask? Task { get; set; }
    public int TaskId { get; set; }
}
