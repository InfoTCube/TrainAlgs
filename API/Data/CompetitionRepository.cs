using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Data;
public class CompetitionRepository : ICompetitionRepository
{
    /// <summary>Minutes added for every submission before the best one.</summary>
    private const int PenaltyPerAttempt = 10;

    private readonly DataContext _context;
    public CompetitionRepository(DataContext context)
    {
        _context = context;
    }

    public async Task AddCompetitionAsync(Competition competition)
    {
        await _context.Competitions.AddAsync(competition);
    }

    public async Task<PagedList<ListedCompetitionDto>> GetCompetitionsToVerifyAsync(ElementParams elementParams)
    {
        var query = _context.Competitions
            .Where(comp => comp.Verified == false && comp.ReviewComment == null)
            .OrderBy(comp => comp.StartDate)
            .Select(Mappers.ListedCompetition);

        return await PagedList<ListedCompetitionDto>.CreateAsync(query, elementParams.PageNumber, elementParams.PageSize);
    }

    public async Task<Competition> GetCompetitionByIdAsync(int id)
    {
        return await _context.Competitions
            .Include(comp => comp.Tasks)
            .Include("Tasks.Author")
            .Include(comp => comp.Organizer)
            .Where(comp => comp.Verified == true)
            .SingleOrDefaultAsync(comp => comp.Id == id);
    }

    public async Task<PagedList<ListedCompetitionDto>> GetCompetitionsAsync(ElementParams compParams)
    {
        var query = _context.Competitions
            .Where(comp => comp.Verified == true)
            .OrderByDescending(comp => comp.EndDate)
            .Select(Mappers.ListedCompetition);

        return await PagedList<ListedCompetitionDto>.CreateAsync(query, compParams.PageNumber, compParams.PageSize);
    }

    public async Task<Competition> GetCompetitionToVerifyByIdAsync(int id)
    {
        var comp = await GetCompetitionToEditAsync(id);
        return comp is { Verified: false, ReviewComment: null } ? comp : null;
    }

    public Task<Competition> GetCompetitionToEditAsync(int id) => _context.Competitions
        .Include("Tasks.Author")
        .Include("Tasks.TestGroups.Tests")
        .Include(comp => comp.Organizer)
        .SingleOrDefaultAsync(comp => comp.Id == id);

    public Task<List<OwnItemDto>> GetOwnCompetitionsAsync(string username) => _context.Competitions
        .Where(comp => comp.Organizer.UserName == username)
        .OrderByDescending(comp => comp.Id)
        .Select(comp => new OwnItemDto { Id = comp.Id.ToString(), Name = comp.Name, Verified = comp.Verified, ReviewComment = comp.ReviewComment })
        .ToListAsync();

    public Task<int> CountParticipantsAsync(int id) =>
        _context.Set<AppUserCompetition>().CountAsync(p => p.CompetitionId == id);

    public Task<bool> HasJoinedAsync(int id, string username) =>
        _context.Set<AppUserCompetition>().AnyAsync(p => p.CompetitionId == id && p.User.UserName == username);

    public async Task JoinAsync(int id, AppUser user)
    {
        await _context.AddAsync(new AppUserCompetition { CompetitionId = id, AppUserId = user.Id });
    }

    public Task<int> CountSubmissionsAsync(int id, int taskId, string username) =>
        _context.Solutions.CountAsync(s => s.CompetitionId == id && s.TaskId == taskId && s.Author.UserName == username);

    // ponytail: the whole ranking at once, page it when competitions reach thousands of people
    public async Task<List<RankingRowDto>> GetRankingAsync(int id)
    {
        var start = await _context.Competitions.Where(c => c.Id == id).Select(c => c.StartDate).SingleAsync();
        var usernames = await _context.Set<AppUserCompetition>().Where(p => p.CompetitionId == id).Select(p => p.User.UserName).ToListAsync();
        var solutions = (await _context.Solutions.Where(s => s.CompetitionId == id && s.Status != Solution.CompilationError)
            .OrderBy(s => s.Id)
            .Select(s => new { s.Author.UserName, s.Task.NameTag, s.Points, s.Date })
            .ToListAsync()).ToLookup(s => s.UserName);

        var ratings = await _context.RatingChanges.Where(r => r.CompetitionId == id).Select(r => new { r.User.UserName, r.Change }).ToDictionaryAsync(r => r.UserName, r => r.Change);

        var rows = usernames.Select(username =>
        {
            var tasks = solutions[username].GroupBy(s => s.NameTag).Select(attempts =>
            {
                var best = attempts.MaxBy(s => s.Points); // the first one of equally good
                var earlier = attempts.TakeWhile(s => s.Points < best.Points).Count();
                var minutes = (int)(DateTime.SpecifyKind(best.Date, DateTimeKind.Local).ToUniversalTime() - start).TotalMinutes;
                return new { NameTag = attempts.Key, best.Points, Penalty = best.Points == 0 ? 0 : minutes + PenaltyPerAttempt * earlier };
            }).ToList();
            return new RankingRowDto
            {
                Username = username, TaskPoints = tasks.ToDictionary(t => t.NameTag, t => t.Points),
                Points = tasks.Sum(t => t.Points), Penalty = tasks.Sum(t => t.Penalty),
                RatingChange = ratings.TryGetValue(username, out var change) ? change : null
            };
        }).OrderByDescending(row => row.Points).ThenBy(row => row.Penalty).ThenBy(row => row.Username).ToList();

        for (var i = 0; i < rows.Count; i++)
            rows[i].Place = i > 0 && (rows[i].Points, rows[i].Penalty) == (rows[i - 1].Points, rows[i - 1].Penalty) ? rows[i - 1].Place : i + 1;
        return rows;
    }
}
