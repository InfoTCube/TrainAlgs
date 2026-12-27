using System.Security.Claims;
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

    public async Task<AlgTask> GetTaskByIdAsync(int id)
    {
        return await _context.Tasks.Where(task => task.Verified == true).Where(task => task.Id == id).FirstOrDefaultAsync();
    }

    public async Task<AlgTask> GetTaskByNameTagAsync(string nameTag)
    {
        var task =  await _context.Tasks
            .Include(task => task.TestGroups)
            .Include("TestGroups.Tests")
            .Include(task => task.Author)
            .Where(task => task.NameTag == nameTag)
            .Where(task => task.Verified == true)
            .SingleOrDefaultAsync();
        
        return task;
    }

    public async Task<AlgTask> GetTaskToVerifyByNameTagAsync(string nameTag)
    {
        var task =  await _context.Tasks
            .Include(task => task.TestGroups)
            .Include("TestGroups.Tests")
            .Where(task => task.NameTag == nameTag)
            .Where(task => task.Verified == false)
            .SingleOrDefaultAsync();

        return task;
    }

    public async Task<PagedList<ListedTaskDto>> GetTasksAsync(ElementParams elementParams)
    {
        var query = _context.Tasks
            .Where(task => task.Verified == true)
            .Include("Solutions.Author")
            .Select(Mappers.ListedTask);

        return await PagedList<ListedTaskDto>.CreateAsync(query, elementParams.PageNumber, elementParams.PageSize);
    }

    public async Task<PagedList<ListedTaskDto>> GetTasksForUserAsync(TaskParams taskParams, string username)
    {
        var query = _context.Tasks
            .Where(task => task.Verified == true)
            .Include("Solutions.Author");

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
            .Where(task => task.Verified == false)
            .Select(Mappers.ListedTask)
            .AsNoTracking();

        return await PagedList<ListedTaskDto>.CreateAsync(query, elementParams.PageNumber, elementParams.PageSize);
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
        return await _context.Tasks.AnyAsync(task => task.NameTag == nameTag
            && task.Solutions.Any(s => s.AuthorId == user.Id && s.Points == 100)
            && !task.Ratings.Any(r => r.UserId == user.Id));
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
