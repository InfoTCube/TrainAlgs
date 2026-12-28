using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[Authorize]
public class SolutionsController : BaseApiController
{
    // Counting and saving go together, or submissions sent at once would get past the limit.
    // ponytail: one lock for one API process, count inside a database transaction when there are more
    private static readonly SemaphoreSlim LimitLock = new(1);

    private readonly IUnitOfWork _unitOfWork;
    private readonly JudgeQueue _judgeQueue;
    private readonly Duels _duels;

    public SolutionsController(IUnitOfWork unitOfWork, JudgeQueue judgeQueue, Duels duels)
    {
        _duels = duels;
        _judgeQueue = judgeQueue;
        _unitOfWork = unitOfWork;
    }

    [HttpGet("forCurrentUser")]
    public async Task<ActionResult<IEnumerable<ListedSolutionDto>>> GetSolutionsForCurrentUser([FromQuery] ElementParams elementParams)
    {
        string username = User.GetUsername();

        var solutions = await _unitOfWork.SolutionRepository.GetSolutionsForUserAsync(username, elementParams);

        Response.AddPaginationHeader(solutions.CurrentPage, solutions.PageSize,
            solutions.TotalCount, solutions.TotalPages);

        return Ok(solutions);
    }

    [HttpGet("forUser/{username}")]
    public async Task<ActionResult<IEnumerable<ListedSolutionDto>>> GetSolutionsForUser([FromQuery] ElementParams elementParams, string username)
    {
        var solutions = await _unitOfWork.SolutionRepository.GetSolutionsForUserAsync(username, elementParams);

        Response.AddPaginationHeader(solutions.CurrentPage, solutions.PageSize,
            solutions.TotalCount, solutions.TotalPages);

        return Ok(solutions);
    }

    [HttpGet("forCurrentUserAndTask/{taskNameTag}")]
    public async Task<ActionResult<IEnumerable<ListedSolutionDto>>> GetSolutionsForCurrentUserForTask([FromQuery] ElementParams elementParams, string taskNameTag)
    {
        string username = User.GetUsername();

        var solutions = await _unitOfWork.SolutionRepository.GetSolutionsForUserForTaskAsync(username, elementParams, taskNameTag);

        Response.AddPaginationHeader(solutions.CurrentPage, solutions.PageSize,
            solutions.TotalCount, solutions.TotalPages);

        return Ok(solutions);
    }

    [HttpGet("forUserAndTask/{username}/{taskNameTag}")]
    public async Task<ActionResult<IEnumerable<ListedSolutionDto>>> GetSolutionsForUserForTask([FromQuery] ElementParams elementParams, string username, string taskNameTag)
    {
        var solutions = await _unitOfWork.SolutionRepository.GetSolutionsForUserForTaskAsync(username, elementParams, taskNameTag);
        
        Response.AddPaginationHeader(solutions.CurrentPage, solutions.PageSize,
            solutions.TotalCount, solutions.TotalPages);

        return Ok(solutions);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SolutionDto>> GetSolution(int id)
    {
        string username = User.GetUsername();
        var solution = await _unitOfWork.SolutionRepository.GetSolutionByIdAsync(id);
        if(solution is null || solution.Author.UserName != username) return NotFound();
        return solution.ToDto();
    }

    /// <summary>Runs a program on the user's own data, within the limits of the task. The result comes through SignalR.</summary>
    [HttpPost("run")]
    [EnableRateLimiting(RateLimits.Submissions)]
    public async Task<ActionResult> Run(NewRunDto run)
    {
        var task = await _unitOfWork.TaskRepository.GetTaskByNameTagAsync(run.AlgTaskTag, User.GetUsername());
        if(task is null) return NotFound("This task doesn't exist...");

        var sent = await _judgeQueue.RunAsync(new RunJobDto
        {
            RunId = run.RunId, UserId = User.GetUserId(), Language = run.Language, Code = run.Code, Input = run.Input,
            TimeLimit = task.TimeLimit, MemoryLimit = task.MemoryLimit
        });
        return sent ? Accepted() : BadRequest("The judge is unavailable. Try again in a moment.");
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Submissions)]
    public async Task<ActionResult<NewSolutionDto>> AddSolution(NewSolutionDto solutionDto)
    {
        string username = User.GetUsername();
        var task = await _unitOfWork.TaskRepository.GetTaskByNameTagAsync(solutionDto.AlgTaskTag, username);
        if(task == null) 
            return NotFound("This task doesn't exist...");

        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);
        // Whoever sees the task while the competition runs is a participant or the organizer, who only tries it out.
        var competition = task.Competition is { HasStarted: true, HasEnded: false } comp && comp.OrganizerId != user.Id ? comp : null;

        Solution solution = new Solution
        {
            Language = solutionDto.Language,
            Code = solutionDto.Code,
            Author = user,
            Task = task,
            Competition = competition,
            Status = Solution.Pending
        };
        if(competition is null) await Save();
        else
        {
            await LimitLock.WaitAsync();
            try
            {
                if(await _unitOfWork.CompetitionRepository.CountSubmissionsAsync(competition.Id, task.Id, username) >= competition.SubmissionsLimit)
                    return BadRequest("You have used all submissions for this task");
                await Save();
            }
            finally
            {
                LimitLock.Release();
            }
        }
        await _judgeQueue.EnqueueAsync(solution.Id);
        await _duels.NotifyAsync(user.Id, task.Id);

        return Accepted(solutionDto);

        async Task Save()
        {
            await _unitOfWork.SolutionRepository.AddSolutionAsync(solution);
            await _unitOfWork.Complete();
        }
    }
}
