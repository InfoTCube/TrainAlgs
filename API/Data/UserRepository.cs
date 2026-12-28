using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace API.Data;
public class UserRepository : IUserRepository
{
    private readonly DataContext _context;
    public UserRepository(DataContext context)
    {
        _context = context;
    }

    public void DeleteUser(AppUser user)
    {
        _context.Users.Remove(user);
    }

    public async Task<MemberDto> GetMemberAsync(string username)
    {
        var now = DateTime.UtcNow;
        var member = await _context.Users
            .Where(user => user.UserName == username)
            .Select(user => new
            {
                user.Created,
                user.LastActive,
                user.Country,
                user.Description,
                IsModerator = user.UserRoles.Any(ur => ur.Role.Name == "Moderator"),
                Ratings = _context.RatingChanges.Where(r => r.UserId == user.Id).OrderBy(r => r.Id).Select(r => new RatingChangeDto
                {
                    CompetitionId = r.CompetitionId, CompetitionName = r.Competition.Name, Date = r.Competition.EndDate, Rating = r.Rating, Change = r.Change
                }).ToList(),
                Solved = user.Solutions.Where(s => s.Points == 100 && (s.Competition == null || s.Competition.EndDate <= now)).Select(s => new { s.TaskId, s.Date }).ToList()
            })
            .SingleOrDefaultAsync();

        return member is null ? null : new MemberDto
        {
            Username = username,
            Created = member.Created,
            LastActive = member.LastActive,
            Country = member.Country,
            Description = member.Description,
            isModerator = member.IsModerator,
            Ratings = member.Ratings,
            // Solving a task again doesn't count
            GraphChart = Mappers.ToGraphChart(member.Solved.GroupBy(s => s.TaskId).Select(task => task.Min(s => s.Date)), DateTime.Today)
        };
    }

    public async Task<AppUser> GetUserByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task<AppUser> GetUserByUsernameAsync(string username)
    {
        return await _context.Users.SingleOrDefaultAsync(user => user.UserName == username);
    }

    public async Task<PagedList<SearchedMemberDto>> SearchForMemberAsync(ElementParams elementParams, string searchText)
    {
        var query = _context.Users
            .Where(user => user.NormalizedUserName.Contains(searchText.ToUpper()))
            .Include("UserRoles.Role")
            .Select(Mappers.SearchedMember);

        return await PagedList<SearchedMemberDto>.CreateAsync(query, elementParams);
    }
    
    /// <summary>Everyone who has a rating, the best first.</summary>
    public async Task<PagedList<LeaderboardRowDto>> GetLeaderboardAsync(ElementParams elementParams)
    {
        var current = _context.RatingChanges.Where(r => !_context.RatingChanges.Any(later => later.UserId == r.UserId && later.Id > r.Id));
        var query = current.OrderByDescending(r => r.Rating).ThenBy(r => r.User.UserName).Select(r => new LeaderboardRowDto
        {
            Place = current.Count(better => better.Rating > r.Rating) + 1,
            Username = r.User.UserName,
            Rating = r.Rating
        });

        return await PagedList<LeaderboardRowDto>.CreateAsync(query, elementParams);
    }

    public void Update(AppUser user)
    {
        _context.Entry(user).State = EntityState.Modified;
    }
}