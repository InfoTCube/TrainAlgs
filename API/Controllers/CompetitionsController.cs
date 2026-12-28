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

    /// <summary>Everyone's rating. It is here and not in users, where it would hide somebody of that name.</summary>
    [HttpGet("leaderboard")]
    public async Task<ActionResult<IEnumerable<LeaderboardRowDto>>> GetLeaderboard([FromQuery] ElementParams elementParams)
    {
        var rows = await _unitOfWork.UserRepository.GetLeaderboardAsync(elementParams);
        Response.AddPaginationHeader(rows.CurrentPage, rows.PageSize, rows.TotalCount, rows.TotalPages);

        return Ok(rows);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CompetitionDto>> GetCompetition(int id)
    {
        var repository = _unitOfWork.CompetitionRepository;
        var comp = await repository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound(NoCompetition);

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
        if(comp is null) return NotFound(NoCompetition);
        if(!comp.HasEnded) return BadRequest("The ranking appears when the competition ends");
        return await _unitOfWork.CompetitionRepository.GetRankingAsync(id);
    }

    [Authorize]
    [HttpPost("{id}/join")]
    public async Task<ActionResult> Join(int id)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionByIdAsync(id);
        if(comp is null) return NotFound(NoCompetition);
        if(comp.HasEnded) return BadRequest("This competition has already ended");

        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(User.GetUsername());
        if(comp.OrganizerId == user.Id) return BadRequest("You can't take part in your own competition");
        if(await _unitOfWork.CompetitionRepository.HasJoinedAsync(id, user.UserName)) return NoContent();

        await _unitOfWork.CompetitionRepository.JoinAsync(id, user);
        await _unitOfWork.Complete();
        return NoContent();
    }

    [Authorize]
    [HttpGet("createdByMe")]
    public async Task<ActionResult<IEnumerable<OwnItemDto>>> GetOwnCompetitions() =>
        await _unitOfWork.CompetitionRepository.GetOwnCompetitionsAsync(User.GetUsername());

    [Authorize]
    [HttpGet("{id}/edit")]
    public async Task<ActionResult<NewCompetitionDto>> GetCompetitionToEdit(int id)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionToEditAsync(id);
        return CanEdit(comp) ? comp.ToEditDto() : NotFound(NoCompetition);
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult> EditCompetition(int id, NewCompetitionDto dto)
    {
        var comp = await _unitOfWork.CompetitionRepository.GetCompetitionToEditAsync(id);
        if(!CanEdit(comp)) return NotFound(NoCompetition);
        if(comp.Verified && comp.HasStarted) return BadRequest("This competition has already started");

        dto.CopyTo(comp);
        comp.ReviewComment = null;
        // Tasks are matched by their order. Nobody could have submitted to them yet.
        var tasks = comp.Tasks.OrderBy(task => task.Id).ToList();
        foreach(var (task, taskDto) in tasks.Zip(dto.Tasks)) taskDto.CopyTo(task);
        foreach(var task in tasks.Skip(dto.Tasks.Count)) _unitOfWork.TaskRepository.Delete(task);
        foreach(var taskDto in dto.Tasks.Skip(tasks.Count))
        {
            var task = taskDto.ToEntity();
            task.Verified = comp.Verified;
            task.Competition = comp;
            await AddTask(task, comp.Organizer);
        }
        await _unitOfWork.Complete();
        return NoContent();
    }

    private bool CanEdit(Competition comp) => comp is not null
        && (User.IsModerator() || (!comp.Verified && comp.Organizer.UserName == User.GetUsername()));

    private async Task AddTask(AlgTask task, AppUser author)
    {
        task.Author = author;
        task.NameTag = await _unitOfWork.TaskRepository.GenerateNameTagAsync(task.Name);
        await _unitOfWork.TaskRepository.AddTaskAsync(task);
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult> CreateCompetition(NewCompetitionDto newCompetitionDto)
    {
        Competition competition = newCompetitionDto.ToEntity();
        string username = User.GetUsername();
        AppUser author = await _unitOfWork.UserRepository.GetUserByUsernameAsync(username);
        competition.Organizer = author;
        foreach(var task in competition.Tasks) await AddTask(task, author);
        await _unitOfWork.CompetitionRepository.AddCompetitionAsync(competition);
        await _unitOfWork.Complete();

        return Ok();
    }
}
