using System.ComponentModel.DataAnnotations;
using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;
public class TasksController : BaseApiController
{
    private readonly IUnitOfWork _unitOfWork;
    public TasksController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListedTaskDto>>> GetTasks([FromQuery] TaskParams taskParams)
    {
        var tasks = await _unitOfWork.TaskRepository.GetTasksAsync(taskParams);
        tasks = await _unitOfWork.TaskRepository.GetTasksWithUserResultsAsync(tasks, User.GetUsername());

        Response.AddPaginationHeader(tasks.CurrentPage, tasks.PageSize,
            tasks.TotalCount, tasks.TotalPages);

        return Ok(tasks);
    }

    [HttpGet("{nameTag}")]
    public async Task<ActionResult<TaskDto>> GetTask(string nameTag)
    {
        string username = User.GetUsername();
        var task = await _unitOfWork.TaskRepository.GetTaskByNameTagAsync(nameTag, username);
        if(task is null) return NotFound("This task doesn't exist...");

        var dto = task.ToDto();
        if(task.Competition is { HasStarted: true, HasEnded: false } comp)
        {
            dto.CompetitionId = comp.Id;
            dto.CompetitionName = comp.Name;
            dto.SubmissionsLeft = comp.SubmissionsLimit - await _unitOfWork.CompetitionRepository.CountSubmissionsAsync(comp.Id, task.Id, username);
        }
        return dto;
    }

    [Authorize]
    [HttpGet("ForCurrentUser")]
    public async Task<ActionResult<IEnumerable<ListedTaskDto>>> GetTasksForUser([FromQuery] TaskParams taskParams)
    {
        var tasks = await _unitOfWork.TaskRepository.GetTasksForUserAsync(taskParams, User.GetUsername());
        tasks = await _unitOfWork.TaskRepository.GetTasksWithUserResultsAsync(tasks, User.GetUsername());

        Response.AddPaginationHeader(tasks.CurrentPage, tasks.PageSize,
            tasks.TotalCount, tasks.TotalPages);

        return Ok(tasks);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<NewTaskDto>> AddTask(NewTaskDto taskDto)
    {
        AlgTask task = taskDto.ToEntity();
        task.NameTag = await _unitOfWork.TaskRepository.GenerateNameTagAsync(task.Name);
        string username = User.GetUsername();
        task.Author = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);

        await _unitOfWork.TaskRepository.AddTaskAsync(task);
        await _unitOfWork.Complete();

        return taskDto;
    }

    /// <summary>The answer is empty when there are no tasks.</summary>
    [HttpGet("taskOfTheDay")] // longer than any name tag, like the ones below
    public async Task<ActionResult<DailyTaskDto>> GetDailyTask() =>
        await _unitOfWork.TaskRepository.GetDailyTaskAsync(User.GetUsername(), DateOnly.FromDateTime(DateTime.Now));

    [HttpGet("onTheMap")]
    public async Task<ActionResult<IEnumerable<StationDto>>> GetMap() =>
        await _unitOfWork.TaskRepository.GetMapAsync(User.GetUsername());

    [Authorize]
    [HttpGet("createdByMe")] // longer than any name tag, so it hides no task
    public async Task<ActionResult<IEnumerable<OwnItemDto>>> GetOwnTasks() =>
        await _unitOfWork.TaskRepository.GetOwnTasksAsync(User.GetUsername());

    /// <summary>Only reads the file. The author checks the tests in the form and then saves the task.</summary>
    [Authorize]
    [HttpPost("readTests")]
    [RequestSizeLimit(8_000_000)]
    public ActionResult<IEnumerable<NewTestGroupDto>> ReadTests(IFormFile file)
    {
        try
        {
            using var stream = file.OpenReadStream();
            return TestArchive.Read(stream);
        }
        catch(InvalidDataException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [Authorize]
    [HttpGet("{nameTag}/edit")]
    public async Task<ActionResult<NewTaskDto>> GetTaskToEdit(string nameTag)
    {
        var task = await _unitOfWork.TaskRepository.GetTaskToEditAsync(nameTag);
        return CanEdit(task) ? task.ToEditDto() : NotFound("This task doesn't exist...");
    }

    [Authorize]
    [HttpPut("{nameTag}")]
    public async Task<ActionResult> EditTask(string nameTag, NewTaskDto taskDto)
    {
        var task = await _unitOfWork.TaskRepository.GetTaskToEditAsync(nameTag);
        if(!CanEdit(task)) return NotFound("This task doesn't exist...");

        taskDto.CopyTo(task);
        task.ReviewComment = null;
        await _unitOfWork.Complete();
        return NoContent();
    }

    // Once a task is verified its author can't change it behind the moderators' backs.
    // Authors edit tasks of a competition together with the competition.
    private bool CanEdit(AlgTask task) => task is not null
        && (User.IsModerator() || (!task.Verified && task.Competition is null && task.Author.UserName == User.GetUsername()));

    [Authorize]
    [HttpPost("RateTask/{nameTag}")]
    public async Task<ActionResult<int>> RateTask(string nameTag, [Range(0, 5)] int rating)
    {
        var task = await _unitOfWork.TaskRepository.GetTaskByNameTagAsync(nameTag, User.GetUsername());
        string username = User.GetUsername();
        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);

        if(task is null) return NotFound("This task doesn't exist...");
        if(!await _unitOfWork.TaskRepository.CanRateTaskAsync(user, nameTag))
            return BadRequest("You can rate a task once, after solving it");

        await _unitOfWork.TaskRepository.RateTaskAsync(user, task, rating);
        await _unitOfWork.Complete();

        return rating;
    }

    [Authorize]
    [HttpGet("CanRateTask/{nameTag}")]
    public async Task<ActionResult<bool>> CanRateTask(string nameTag)
    {
        string username = User.GetUsername();
        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);

        return await _unitOfWork.TaskRepository.CanRateTaskAsync(user, nameTag);
    }
}
