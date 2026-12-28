using API.Data;
using API.Entities;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

/// <summary>Rates every competition once, shortly after it ends. Works like Elo: everyone plays everyone else.</summary>
public class Ratings(IServiceScopeFactory scopes, ILogger<Ratings> logger) : BackgroundService
{
    public const int Start = 1000;
    private const int MaxChange = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                bool rated;
                do rated = await RateNextAsync(scope.ServiceProvider.GetRequiredService<DataContext>(), stoppingToken);
                while (rated);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not rate a competition");
            }
            catch (OperationCanceledException) { return; }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).AsTask().ContinueWith(tick => tick.IsCompletedSuccessfully && tick.Result, TaskScheduler.Default));
    }

    /// <summary>Rates the competition that ended first. False when there is none to rate now.</summary>
    // ponytail: for one API process, two could rate the same competition at once
    public static async Task<bool> RateNextAsync(DataContext context, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var competition = await context.Competitions.Where(c => c.Verified && !c.Rated && c.EndDate <= now)
            .OrderBy(c => c.EndDate).ThenBy(c => c.Id).FirstOrDefaultAsync(ct);
        // Later ones wait too, as ratings depend on the order
        if (competition is null || await context.Solutions.AnyAsync(s => s.CompetitionId == competition.Id && s.Status == Solution.Pending, ct)) return false;

        var ranking = (await new CompetitionRepository(context).GetRankingAsync(competition.Id)).Where(row => row.TaskPoints!.Count > 0).ToList();
        var names = ranking.Select(row => row.Username).ToList();
        var users = await context.Users.Where(u => names.Contains(u.UserName))
            .Select(u => new { u.Id, u.UserName, Rating = context.RatingChanges.Where(r => r.UserId == u.Id).OrderByDescending(r => r.Id).Select(r => (int?)r.Rating).FirstOrDefault() })
            .ToDictionaryAsync(u => u.UserName!, ct);

        var players = ranking.Select(row => (row.Place, Rating: users[row.Username!].Rating ?? Start)).ToList();
        foreach (var (row, change) in ranking.Zip(Changes(players)))
        {
            var user = users[row.Username!];
            context.RatingChanges.Add(new RatingChange { UserId = user.Id, CompetitionId = competition.Id, Change = change, Rating = (user.Rating ?? Start) + change });
        }
        competition.Rated = true;
        await context.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Beating somebody stronger gives more than beating somebody weaker. Playing alone changes nothing.</summary>
    public static int[] Changes(IReadOnlyList<(int Place, int Rating)> players) => players.Select((me, i) =>
    {
        if (players.Count < 2) return 0;
        var result = players.Where((_, j) => j != i).Sum(other =>
            (1 + Math.Sign(other.Place - me.Place)) / 2.0 - 1 / (1 + Math.Pow(10, (other.Rating - me.Rating) / 400.0)));
        return (int)Math.Round(MaxChange * result / (players.Count - 1));
    }).ToArray();
}
