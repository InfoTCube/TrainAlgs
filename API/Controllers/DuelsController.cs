using API.DTOs;
using API.Extensions;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[Authorize]
public class DuelsController(Duels duels) : BaseApiController
{
    private const string NotFoundMessage = "This duel doesn't exist, or two other people are playing it";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DuelDto>>> GetRecent() => await duels.GetRecentAsync(User.GetUserId());

    [HttpPost]
    public async Task<ActionResult<DuelDto>> Create(NewDuelDto dto)
    {
        if(dto.Tag is not null && !NewTaskDto.AllTags.Contains(dto.Tag)) return BadRequest("Unknown tag");
        return new DuelDto { Code = await duels.CreateAsync(User.GetUserId(), dto) };
    }

    // 400 instead of 404, so that the page can explain what happened to the link
    [HttpGet("{code}")]
    public async Task<ActionResult<DuelDto>> Get(string code) =>
        await duels.GetAsync(code, User.GetUserId()) is { } duel ? duel : BadRequest(NotFoundMessage);

    [HttpPost("{code}/join")]
    public async Task<ActionResult> Join(string code) =>
        await duels.JoinAsync(code, User.GetUserId()) is { } problem ? BadRequest(problem) : NoContent();
}
