using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Data;
public class CompetitionRepository : ICompetitionRepository
{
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
        var usernames = await _context.Set<AppUserCompetition>().Where(p => p.CompetitionId == id).Select(p => p.User.UserName).ToListAsync();
        var best = await _context.Solutions.Where(s => s.CompetitionId == id)
            .GroupBy(s => new { s.Author.UserName, s.Task.NameTag })
            .Select(group => new { group.Key.UserName, group.Key.NameTag, Points = group.Max(s => s.Points) })
            .ToListAsync();

        var rows = usernames.Select(username =>
        {
            var points = best.Where(b => b.UserName == username).ToDictionary(b => b.NameTag, b => b.Points);
            return new RankingRowDto { Username = username, TaskPoints = points, Points = points.Values.Sum() };
        }).OrderByDescending(row => row.Points).ThenBy(row => row.Username).ToList();

        for (var i = 0; i < rows.Count; i++)
            rows[i].Place = i > 0 && rows[i].Points == rows[i - 1].Points ? rows[i - 1].Place : i + 1;
        return rows;
    }
}
