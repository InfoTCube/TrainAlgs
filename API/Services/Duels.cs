using System.Security.Cryptography;
using API.Data;
using API.DTOs;
using API.Entities;
using API.SignalR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

public class Duels(DataContext context, IHubContext<PresenceHub> hub)
{
    private const string Accepted = "Accepted"; // same in JudgeAPI/Judge.cs

    /// <summary>Returns the code, or null when the invited person isn't a friend.</summary>
    public async Task<string?> CreateAsync(int hostId, NewDuelDto dto)
    {
        int? invitedId = null;
        if (dto.Friend is not null)
        {
            invitedId = await context.FriendRequests
                .Where(r => r.FromId == hostId && r.To!.UserName == dto.Friend && context.FriendRequests.Any(back => back.FromId == r.ToId && back.ToId == hostId))
                .Select(r => (int?)r.ToId).SingleOrDefaultAsync();
            if (invitedId is null) return null;
            // A new invitation replaces the one they haven't answered
            await context.Duels.Where(d => d.HostId == hostId && d.InvitedId == invitedId && d.GuestId == null).ExecuteDeleteAsync();
        }

        // No letters or digits that look alike, as people may type the code in
        var duel = new Duel { Code = RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 10), HostId = hostId, InvitedId = invitedId, Minutes = dto.Minutes, Tag = dto.Tag };
        context.Duels.Add(duel);
        await context.SaveChangesAsync();
        await NotifyInvitedAsync(invitedId);
        return duel.Code;
    }

    /// <summary>Starts the duel. Returns what went wrong, or null.</summary>
    public async Task<string?> JoinAsync(string code, int guestId)
    {
        var duel = await context.Duels.AsNoTracking().SingleOrDefaultAsync(d => d.Code == code);
        if (duel is null) return "This duel doesn't exist";
        if (duel.HostId == guestId) return "Send the link to somebody else, you can't play against yourself";
        if (duel.InvitedId is not null && duel.InvitedId != guestId) return "This duel is for somebody else";

        var taskId = await PickTaskAsync(duel, guestId);
        if (taskId is null) return "There is no task for this duel";

        var now = DateTime.UtcNow;
        // Two people can open the link at once, only one of them gets in
        var joined = await context.Duels.Where(d => d.Id == duel.Id && d.GuestId == null).ExecuteUpdateAsync(set => set
            .SetProperty(d => d.GuestId, guestId).SetProperty(d => d.TaskId, taskId)
            .SetProperty(d => d.StartDate, now).SetProperty(d => d.EndDate, now.AddMinutes(duel.Minutes)));
        if (joined == 0) return "Somebody else has already joined this duel";

        await hub.Clients.User(duel.HostId.ToString()).SendAsync("DuelChanged", code);
        await NotifyInvitedAsync(duel.InvitedId);
        return null;
    }

    /// <summary>For the host and the invited friend, before the duel starts. False when it can't be done.</summary>
    public async Task<bool> CancelAsync(string code, int userId)
    {
        var duel = await context.Duels.AsNoTracking().SingleOrDefaultAsync(d => d.Code == code && (d.HostId == userId || d.InvitedId == userId));
        if (duel is null || await context.Duels.Where(d => d.Id == duel.Id && d.GuestId == null).ExecuteDeleteAsync() == 0) return false;

        await hub.Clients.User(duel.HostId.ToString()).SendAsync("DuelChanged", code);
        await NotifyInvitedAsync(duel.InvitedId);
        return true;
    }

    // Invitations come together with friends, see Friends.GetAsync
    private Task NotifyInvitedAsync(int? invitedId) => invitedId is null ? Task.CompletedTask : hub.Clients.User(invitedId.ToString()!).SendAsync("FriendsChanged");

    // One that neither has solved, or any when there is none. Never one that either of them wrote.
    private async Task<int?> PickTaskAsync(Duel duel, int guestId)
    {
        var now = DateTime.UtcNow;
        var tasks = context.Tasks.Where(t => t.Verified && (t.Competition == null || t.Competition.EndDate <= now) && t.AuthorId != duel.HostId && t.AuthorId != guestId);
        if (duel.Tag != null) tasks = tasks.Where(t => t.Tags.Contains(duel.Tag));
        return await tasks
            .OrderBy(t => t.Solutions!.Any(s => (s.AuthorId == duel.HostId || s.AuthorId == guestId) && s.Status == Accepted))
            .ThenBy(t => EF.Functions.Random())
            .Select(t => (int?)t.Id).FirstOrDefaultAsync();
    }

    /// <summary>Null when there is no such duel, or it is for two other people.</summary>
    public async Task<DuelDto?> GetAsync(string code, int userId)
    {
        var duel = await WithPlayers().SingleOrDefaultAsync(d => d.Code == code);
        var rivalId = duel?.GuestId ?? duel?.InvitedId;
        return duel is null || (rivalId != null && rivalId != userId && duel.HostId != userId) ? null : await ToDtoAsync(duel);
    }

    public async Task<List<DuelDto>> GetRecentAsync(int userId)
    {
        var result = new List<DuelDto>();
        foreach (var duel in await WithPlayers().Where(d => d.HostId == userId || d.GuestId == userId).OrderByDescending(d => d.Id).Take(20).ToListAsync())
            result.Add(await ToDtoAsync(duel));
        return result;
    }

    /// <summary>Call when somebody sends a solution and when it is judged. Tells both players if that belongs to a duel.</summary>
    public async Task NotifyAsync(int userId, int taskId)
    {
        // A solution sent in the last second can be judged after the end
        var since = DateTime.UtcNow.AddMinutes(-10);
        var duels = await context.Duels.Where(d => d.TaskId == taskId && d.EndDate > since && (d.HostId == userId || d.GuestId == userId))
            .Select(d => new { d.Code, d.HostId, d.GuestId }).ToListAsync();
        foreach (var duel in duels)
            await hub.Clients.Users(duel.HostId.ToString(), duel.GuestId.ToString()!).SendAsync("DuelChanged", duel.Code);
    }

    private IQueryable<Duel> WithPlayers() => context.Duels.AsNoTracking().Include(d => d.Host).Include(d => d.Guest).Include(d => d.Invited).Include(d => d.Task);

    private async Task<DuelDto> ToDtoAsync(Duel duel)
    {
        var dto = new DuelDto { Code = duel.Code, Minutes = duel.Minutes, Tag = duel.Tag, Invited = duel.Invited?.UserName, State = "Waiting", Players = [new() { Username = duel.Host!.UserName }] };
        if (duel.GuestId is null) return dto;

        var (start, end) = (duel.StartDate!.Value.ToLocalTime(), duel.EndDate!.Value.ToLocalTime()); // dates of solutions are local
        var solutions = await context.Solutions
            .Where(s => s.TaskId == duel.TaskId && (s.AuthorId == duel.HostId || s.AuthorId == duel.GuestId) && s.Date >= start && s.Date <= end)
            .OrderBy(s => s.Id)
            .Select(s => new Attempt(s.Id, s.AuthorId, s.Status!, s.Points, s.TestGroups!.Where(g => g.Number != 0).SelectMany(g => g.Tests!).Count(t => t.Status == "Ok")))
            .ToListAsync();

        dto.EndDate = duel.EndDate;
        dto.TaskTag = duel.Task!.NameTag;
        dto.TaskName = duel.Task.Name;
        dto.Tests = await context.Tasks.Where(t => t.Id == duel.TaskId).SelectMany(t => t.TestGroups!).Where(g => g.Number != 0).SelectMany(g => g.Tests!).CountAsync();
        dto.Players = new[] { duel.Host, duel.Guest! }.Select(user =>
        {
            var own = solutions.Where(s => s.AuthorId == user.Id).ToList();
            var best = own.OrderByDescending(s => s.Points).ThenByDescending(s => s.Passed).FirstOrDefault();
            return new DuelPlayerDto { Username = user.UserName, Submissions = own.Count, Checking = own.Any(s => s.Status == Solution.Pending), Points = best?.Points ?? 0, Passed = best?.Passed ?? 0 };
        }).ToList();

        var (finished, winnerId) = Result(solutions, duel.EndDate <= DateTime.UtcNow);
        dto.State = finished ? "Finished" : "Running";
        dto.Winner = new[] { duel.Host, duel.Guest! }.SingleOrDefault(user => user.Id == winnerId)?.UserName;
        return dto;
    }

    public record Attempt(int Id, int AuthorId, string Status, int Points, int Passed);

    /// <summary>
    /// The first full solution wins. When the time is up, more points win, and with equal points whoever got them first.
    /// Solutions still being judged count by when they were sent, so the result waits for them.
    /// </summary>
    public static (bool Finished, int? WinnerId) Result(IReadOnlyCollection<Attempt> attempts, bool timeIsUp)
    {
        var firstPending = attempts.Where(a => a.Status == Solution.Pending).Select(a => a.Id).DefaultIfEmpty(int.MaxValue).Min();
        var solved = attempts.Where(a => a.Status == Accepted).MinBy(a => a.Id);
        if (solved != null && solved.Id < firstPending) return (true, solved.AuthorId);
        if (!timeIsUp || firstPending != int.MaxValue) return (false, null);
        return (true, attempts.Where(a => a.Points > 0).OrderByDescending(a => a.Points).ThenBy(a => a.Id).FirstOrDefault()?.AuthorId);
    }
}
