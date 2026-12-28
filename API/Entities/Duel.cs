namespace API.Entities;

/// <summary>
/// Two people solve the same task, whoever solves it first wins. The result isn't stored: it follows from their solutions.
/// Dates are in UTC.
/// </summary>
public class Duel
{
    public int Id { get; set; }
    /// <summary>Secret part of the invitation link.</summary>
    public string Code { get; set; } = "";
    public int Minutes { get; set; }
    /// <summary>Topic of the task, any when null.</summary>
    public string? Tag { get; set; }
    public AppUser? Host { get; set; }
    public int HostId { get; set; }
    /// <summary>The only one who can join, anybody with the link when null.</summary>
    public AppUser? Invited { get; set; }
    public int? InvitedId { get; set; }
    // The rest is set when somebody accepts the invitation
    public AppUser? Guest { get; set; }
    public int? GuestId { get; set; }
    public AlgTask? Task { get; set; }
    public int? TaskId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
