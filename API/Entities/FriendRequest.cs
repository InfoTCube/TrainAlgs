using Microsoft.EntityFrameworkCore;

namespace API.Entities;

/// <summary>Somebody wants to be friends with somebody else. Two people are friends when both have asked.</summary>
[PrimaryKey(nameof(FromId), nameof(ToId))]
public class FriendRequest
{
    public AppUser? From { get; set; }
    public int FromId { get; set; }
    public AppUser? To { get; set; }
    public int ToId { get; set; }
}
