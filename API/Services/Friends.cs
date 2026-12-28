using API.Data;
using API.DTOs;
using API.Entities;
using API.SignalR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

public class Friends(DataContext context, IHubContext<PresenceHub> hub)
{
    public async Task<FriendsDto> GetAsync(int userId)
    {
        var sent = await context.FriendRequests.Where(r => r.FromId == userId).Select(r => r.To!.UserName!).ToListAsync();
        var received = await context.FriendRequests.Where(r => r.ToId == userId).Select(r => r.From!.UserName!).ToListAsync();
        var both = sent.Intersect(received).ToList();
        var now = DateTime.UtcNow;
        return new FriendsDto
        {
            Incoming = received.Except(both).Order().ToList(),
            Sent = sent.Except(both).Order().ToList(),
            Friends = await context.Users.Where(u => both.Contains(u.UserName!)).OrderBy(u => u.NormalizedUserName).Select(u => new FriendDto
            {
                Username = u.UserName, LastActive = u.LastActive,
                Rating = context.RatingChanges.Where(r => r.UserId == u.Id).OrderByDescending(r => r.Id).Select(r => (int?)r.Rating).FirstOrDefault(),
                // Results of a competition are secret until it ends
                Solved = u.Solutions!.Where(s => s.Points == 100 && (s.Competition == null || s.Competition.EndDate <= now)).Select(s => s.TaskId).Distinct().Count()
            }).ToListAsync(),
            Duels = await context.Duels.Where(d => d.InvitedId == userId && d.GuestId == null).OrderByDescending(d => d.Id)
                .Select(d => new DuelInvitationDto { Code = d.Code, Username = d.Host!.UserName, Minutes = d.Minutes }).ToListAsync()
        };
    }

    /// <summary>Asks somebody to be friends, or agrees when they have asked first.</summary>
    public async Task AddAsync(int userId, int otherId)
    {
        if (await context.FriendRequests.AnyAsync(r => r.FromId == userId && r.ToId == otherId)) return;
        var request = new FriendRequest { FromId = userId, ToId = otherId };
        context.FriendRequests.Add(request);
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateException) when (context.FriendRequests.AsNoTracking().Any(r => r.FromId == userId && r.ToId == otherId))
        {
            context.Entry(request).State = EntityState.Detached; // a double click
        }
        await NotifyAsync(userId, otherId);
    }

    /// <summary>Takes a request back, declines one or ends a friendship.</summary>
    public async Task RemoveAsync(int userId, int otherId)
    {
        var removed = await context.FriendRequests
            .Where(r => (r.FromId == userId && r.ToId == otherId) || (r.FromId == otherId && r.ToId == userId)).ExecuteDeleteAsync();
        if (removed > 0) await NotifyAsync(userId, otherId);
    }

    private Task NotifyAsync(int userId, int otherId) => hub.Clients.Users(userId.ToString(), otherId.ToString()).SendAsync("FriendsChanged");
}
