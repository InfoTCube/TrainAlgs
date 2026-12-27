using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

public class CompetitionsController : BaseApiController
{
    private readonly IUnitOfWork _unitOfWork;
    public CompetitionsController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListedCompetitionDto>>> GetCompetitions([FromQuery] ElementParams compParams)
    {
        var comps = await _unitOfWork.CompetitionRepository.GetCompetitionsAsync(compParams);

        Response.AddPaginationHeader(comps.CurrentPage, comps.PageSize,
            comps.TotalCount, comps.TotalPages);

        return Ok(comps);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<ActionResult<CompetitionDto>> GetCompetition(int id)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound("This competition doesn't exist...");
        return Ok(comp.ToDto());
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult> CreateCompetition(NewCompetitionDto newCompetitionDto)
    {
        Competition competition = newCompetitionDto.ToEntity();
        string username = User.GetUsername();
        AppUser author = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);
        competition.Organizer = author;
        foreach(var task in competition.Tasks)
        {
            task.Author = author;
            task.NameTag = await _unitOfWork.TaskRepository.GenerateNameTagAsync(task.Name);
            await _unitOfWork.TaskRepository.AddTaskAsync(task);
        }
        await _unitOfWork.CompetitionRepository.AddCompetitionAsync(competition);
        await _unitOfWork.Complete();

        return Ok();
    }
}
