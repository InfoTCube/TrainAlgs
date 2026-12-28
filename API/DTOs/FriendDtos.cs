namespace API.DTOs;
public class FriendsDto
{
    public List<FriendDto> Friends { get; set; } = [];
    /// <summary>Who waits for the user's answer.</summary>
    public List<string> Incoming { get; set; } = [];
    /// <summary>Who hasn't answered the user yet.</summary>
    public List<string> Sent { get; set; } = [];
    /// <summary>Duels that friends invite the user to.</summary>
    public List<DuelInvitationDto> Duels { get; set; } = [];
}

public class FriendDto
{
    public string? Username { get; set; }
    public DateTime LastActive { get; set; }
    /// <summary>Null before the first competition.</summary>
    public int? Rating { get; set; }
    /// <summary>How many different tasks they have solved.</summary>
    public int Solved { get; set; }
}

public class DuelInvitationDto
{
    public string? Code { get; set; }
    public string? Username { get; set; }
    public int Minutes { get; set; }
}
