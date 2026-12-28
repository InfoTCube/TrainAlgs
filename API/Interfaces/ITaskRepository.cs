using API.DTOs;
using API.Entities;
using API.Helpers;
using static API.Helpers.TaskParams;

namespace API.Interfaces;
public interface ITaskRepository
{
    void Update(AlgTask task);
    void Delete(AlgTask task);
    Task AddTaskAsync(AlgTask task);
    Task RateTaskAsync(AppUser user, AlgTask task, int rating);
    Task<bool> CanRateTaskAsync(AppUser user, string nameTag);
    Task<string> GenerateNameTagAsync(string name);
    Task<AlgTask> GetTaskByNameTagAsync(string nameTag, string username);
    Task<AlgTask> GetTaskToVerifyByNameTagAsync(string nameTag);
    /// <summary>Any task with all its tests, whatever its state. Check who asks.</summary>
    Task<AlgTask> GetTaskToEditAsync(string nameTag);
    /// <summary>Tasks of the user, without those that belong to competitions.</summary>
    Task<List<OwnItemDto>> GetOwnTasksAsync(string username);
    Task<PagedList<ListedTaskDto>> GetTasksAsync(ElementParams elementParams);
    Task<PagedList<ListedTaskDto>> GetTasksForUserAsync(TaskParams taskParams, string username);
    Task<PagedList<ListedTaskDto>> GetTasksToVerifyAsync(ElementParams elementParams);
    Task<PagedList<ListedTaskDto>> GetTasksWithUserResultsAsync(PagedList<ListedTaskDto> tasks, string username);
}