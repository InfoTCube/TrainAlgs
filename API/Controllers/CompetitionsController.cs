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

    [HttpGet("{id}")]
    public async Task<ActionResult<CompetitionDto>> GetCompetition(int id)
    {
        var repository = _unitOfWork.CompetitionRepository;
        var comp = await repository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound("This competition doesn't exist...");

        string username = User.GetUsername();
        var dto = comp.ToDto();
        dto.Participants = await repository.CountParticipantsAsync(id);
        dto.Joined = await repository.HasJoinedAsync(id, username);

        // Same rule as TaskRepository.VisibleTo
        if(!comp.HasEnded && comp.Organizer.UserName != username && !(comp.HasStarted && dto.Joined)) dto.Tasks = null;
        else if(dto.Joined && !comp.HasEnded)
            foreach(var (task, taskDto) in comp.Tasks.Zip(dto.Tasks))
                taskDto.SubmissionsLeft = comp.SubmissionsLimit - await repository.CountSubmissionsAsync(id, task.Id, username);
        return dto;
    }

    [HttpGet("{id}/ranking")]
    public async Task<ActionResult<IEnumerable<RankingRowDto>>> GetRanking(int id)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound("This competition doesn't exist...");
        if(!comp.HasEnded) return BadRequest("The ranking appears when the competition ends");
        return await _unitOfWork.CompetitionRepository.GetRankingAsync(id);
    }

    [Authorize]
    [HttpPost("{id}/join")]
    public async Task<ActionResult> Join(int id)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound("This competition doesn't exist...");
        if(comp.HasEnded) return BadRequest("This competition has already ended");

        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(User.GetUsername());
        if(comp.OrganizerId == user.Id) return BadRequest("You can't take part in your own competition");
        if(await _unitOfWork.CompetitionRepository.HasJoinedAsync(id, user.UserName)) return NoContent();

        await _unitOfWork.CompetitionRepository.JoinAsync(id, user);
        await _unitOfWork.Complete();
        return NoContent();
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
