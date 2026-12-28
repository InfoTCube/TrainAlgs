using System.ComponentModel.DataAnnotations;

namespace API.DTOs;
public class NewDuelDto
{
    [Range(5, 180, ErrorMessage = "A duel can last from 5 to 180 minutes")]
    public int Minutes { get; set; }
    public string? Tag { get; set; }
    /// <summary>Username of the friend to invite. Anybody with the link can join when null.</summary>
    public string? Friend { get; set; }
}

public class DuelDto
{
    public string? Code { get; set; }
    public int Minutes { get; set; }
    public string? Tag { get; set; }
    /// <summary>Waiting for a guest, Running or Finished.</summary>
    public string? State { get; set; }
    /// <summary>The only one who can join, anybody with the link when null.</summary>
    public string? Invited { get; set; }
    public DateTime? EndDate { get; set; }
    public string? TaskTag { get; set; }
    public string? TaskName { get; set; }
    /// <summary>How many scored tests the task has.</summary>
    public int Tests { get; set; }
    /// <summary>The host, then the guest.</summary>
    public List<DuelPlayerDto> Players { get; set; } = [];
    /// <summary>Null in a draw and before the end.</summary>
    public string? Winner { get; set; }
}

public class DuelPlayerDto
{
    public string? Username { get; set; }
    public int Submissions { get; set; }
    /// <summary>A solution is with the judge right now.</summary>
    public bool Checking { get; set; }
    public int Points { get; set; }
    /// <summary>Scored tests passed by the best solution.</summary>
    public int Passed { get; set; }
}
