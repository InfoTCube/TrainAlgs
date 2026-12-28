using System.Linq.Expressions;
using API.DTOs;
using API.Entities;
using API.Helpers;
using API.Interfaces;
using Microsoft.EntityFrameworkCore;
using static API.Helpers.TaskParams;

namespace API.Data;
public class TaskRepository : ITaskRepository
{
    private readonly DataContext _context;
    public TaskRepository(DataContext context)
    {
        _context = context;
    }

    public async Task AddTaskAsync(AlgTask task)
    {
        await _context.Tasks.AddAsync(task);
    }

    // Tasks of a competition are secret before it starts, only for participants while it runs and for everyone afterwards.
    private static Expression<Func<AlgTask, bool>> VisibleTo(string username, DateTime now) => task => task.Verified
        && (task.Competition == null || task.Competition.EndDate <= now || task.Competition.Organizer.UserName == username
            || (task.Competition.StartDate <= now && task.Competition.Participants.Any(p => p.User.UserName == username)));

    private static Expression<Func<AlgTask, bool>> VisibleToAll(DateTime now) => task => task.Verified
        && (task.Competition == null || task.Competition.EndDate <= now);

    public async Task<AlgTask> GetTaskByNameTagAsync(string nameTag, string username)
    {
        var task =  await _context.Tasks
            .Include(task => task.TestGroups)
            .Include("TestGroups.Tests")
            .Include(task => task.Author)
            .Include(task => task.Competition)
            .Where(task => task.NameTag == nameTag)
            .Where(VisibleTo(username, DateTime.UtcNow))
            .SingleOrDefaultAsync();
        
        return task;
    }

    public async Task<AlgTask> GetTaskToVerifyByNameTagAsync(string nameTag)
    {
        var task =  await _context.Tasks
            .Include(task => task.TestGroups)
            .Include("TestGroups.Tests")
            .Where(task => task.NameTag == nameTag)
            .Where(task => task.Verified == false && task.ReviewComment == null && task.Competition == null)
            .SingleOrDefaultAsync();

        return task;
    }

    public Task<AlgTask> GetTaskToEditAsync(string nameTag) => _context.Tasks
        .Include("TestGroups.Tests")
        .Include(task => task.Author)
        .Include(task => task.Competition)
        .SingleOrDefaultAsync(task => task.NameTag == nameTag);

    // ponytail: all at once, page it when somebody writes hundreds of tasks
    public Task<List<OwnItemDto>> GetOwnTasksAsync(string username) => _context.Tasks
        .Where(task => task.Author.UserName == username && task.Competition == null)
        .OrderByDescending(task => task.Id)
        .Select(task => new OwnItemDto { Id = task.NameTag, Name = task.Name, Verified = task.Verified, ReviewComment = task.ReviewComment })
        .ToListAsync();

    public async Task<PagedList<ListedTaskDto>> GetTasksAsync(TaskParams taskParams)
    {
        return await PagedList<ListedTaskDto>.CreateAsync(Find(taskParams).Select(Mappers.ListedTask), taskParams.PageNumber, taskParams.PageSize);
    }

    // ponytail: SQLite ignores the case of English letters only, so "łuk" doesn't find "Łuk"
    private IQueryable<AlgTask> Find(TaskParams taskParams)
    {
        var query = _context.Tasks.Where(VisibleToAll(DateTime.UtcNow));
        var search = taskParams.Search?.Trim().ToLowerInvariant();
        if(!string.IsNullOrEmpty(search)) query = query.Where(task => task.Name.ToLower().Contains(search) || task.NameTag.ToLower().Contains(search));
        if(!string.IsNullOrEmpty(taskParams.Tag)) query = query.Where(task => task.Tags.Contains(taskParams.Tag));
        return query.OrderBy(task => task.Id);
    }

    public async Task<PagedList<ListedTaskDto>> GetTasksForUserAsync(TaskParams taskParams, string username)
    {
        var query = Find(taskParams);

        query = taskParams.TaskStatus switch 
        {
            Status.Default => query,
            Status.NotAttempted => query.Where(task => task.Solutions.Where(s => s.Author.UserName == username).Count() == 0),
            Status.Solved => query.Where(task => task.Solutions.Where(s => s.Author.UserName == username).Max(s => s.Points) == 100),
            Status.Attempted => query.Where(task => task.Solutions.Where(s => s.Author.UserName == username).Max(s => s.Points) >= 0 
                && task.Solutions.Where(s => s.Author.UserName == username).Max(s => s.Points) < 100)
        };

        return await PagedList<ListedTaskDto>.CreateAsync(query.Select(Mappers.ListedTask), taskParams.PageNumber, taskParams.PageSize);
    }

    public async Task<PagedList<ListedTaskDto>> GetTasksToVerifyAsync(ElementParams elementParams)
    {
        var query = _context.Tasks
            .Where(task => task.Verified == false && task.ReviewComment == null && task.Competition == null)
            .Select(Mappers.ListedTask)
            .AsNoTracking();

        return await PagedList<ListedTaskDto>.CreateAsync(query, elementParams.PageNumber, elementParams.PageSize);
    }

    public void Delete(AlgTask task)
    {
        _context.Tasks.Remove(task);
    }

    public void Update(AlgTask task)
    {
        _context.Entry(task).State = EntityState.Modified;
    }

    public async Task<PagedList<ListedTaskDto>> GetTasksWithUserResultsAsync(PagedList<ListedTaskDto> tasks, string username)
    {
        foreach(var task in tasks)
        {
            var userSolutions = _context.Solutions
                .Include(s => s.Author)
                .Include(s => s.Task)
                .Where(s => s.Author.UserName == username)
                .Where(s => s.Task.NameTag == task.NameTag);
            task.UserScore = userSolutions.Count() != 0 ? userSolutions.Max(s => s.Points) : -1;
        }

        return tasks;
    }

    public async Task RateTaskAsync(AppUser user, AlgTask task, int rating)
    {
        var rate = new Rating 
        {
            User = user,
            Task = task,
            Rate = rating
        };

        await _context.Ratings.AddAsync(rate);
    }

    public async Task<bool> CanRateTaskAsync(AppUser user, string nameTag)
    {
        return await _context.Solutions.Where(Mappers.ResultsArePublic(DateTime.UtcNow))
            .AnyAsync(s => s.AuthorId == user.Id && s.Points == 100 && s.Task.NameTag == nameTag
                && !s.Task.Ratings.Any(r => r.UserId == user.Id));
    }

    // Counts unverified tasks and those not saved yet, so one competition can add several alike names.
    public async Task<string> GenerateNameTagAsync(string name)
    {
        var prefix = name.Substring(0, 3).ToUpper();
        var taken = (await _context.Tasks.Where(task => task.NameTag.StartsWith(prefix)).Select(task => task.NameTag).ToListAsync())
            .Concat(_context.Tasks.Local.Select(task => task.NameTag))
            .ToHashSet();

        var nameTag = prefix;
        int counter = 1;
        while (taken.Contains(nameTag)) nameTag = $"{prefix}{counter++}";
        return nameTag;
    }
}
