using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Authorize]
public class SolutionsController : BaseApiController
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly JudgeQueue _judgeQueue;

    public SolutionsController(IUnitOfWork unitOfWork, JudgeQueue judgeQueue)
    {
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
        if(solution is null) return NotFound();
        if(solution.Author.UserName != username) return Unauthorized();
        return solution.ToDto();
    }

    [HttpPost]
    public async Task<ActionResult<NewSolutionDto>> AddSolution(NewSolutionDto solutionDto)
    {
        string username = User.GetUsername();
        var task = await _unitOfWork.TaskRepository.GetTaskByNameTagAsync(solutionDto.AlgTaskTag);
        if(task == null) 
            return NotFound("This task doesn't exist...");

        Solution solution = new Solution
        {
            Language = solutionDto.Language,
            Code = solutionDto.Code,
            Author = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username),
            Task = task,
            Status = Solution.Pending
        };
        await _unitOfWork.SolutionRepository.AddSolutionAsync(solution);
        await _unitOfWork.Complete();
        await _judgeQueue.EnqueueAsync(solution.Id);

        return Accepted(solutionDto);
    }
}
