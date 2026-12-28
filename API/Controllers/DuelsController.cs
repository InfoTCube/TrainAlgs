using API.DTOs;
using API.Extensions;
using API.Helpers;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[Authorize]
public class DuelsController(Duels duels) : BaseApiController
{
    private const string NotFoundMessage = "This duel doesn't exist, or it is for two other people";

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DuelDto>>> GetRecent() => await duels.GetRecentAsync(User.GetUserId());

    [HttpPost]
    [EnableRateLimiting(RateLimits.Invitations)]
    public async Task<ActionResult<DuelDto>> Create(NewDuelDto dto)
    {
        if(dto.Tag is not null && !NewTaskDto.AllTags.Contains(dto.Tag)) return BadRequest("Unknown tag");
        return await duels.CreateAsync(User.GetUserId(), dto) is { } code ? new DuelDto { Code = code } : BadRequest("You can invite only your friends");
    }

    // 400 instead of 404, so that the page can explain what happened to the link
    [HttpGet("{code}")]
    public async Task<ActionResult<DuelDto>> Get(string code) =>
        await duels.GetAsync(code, User.GetUserId()) is { } duel ? duel : BadRequest(NotFoundMessage);

    [HttpPost("{code}/join")]
    public async Task<ActionResult> Join(string code) =>
        await duels.JoinAsync(code, User.GetUserId()) is { } problem ? BadRequest(problem) : NoContent();

    /// <summary>The host takes the invitation back, or the invited friend declines it.</summary>
    [HttpDelete("{code}")]
    public async Task<ActionResult> Cancel(string code) =>
        await duels.CancelAsync(code, User.GetUserId()) ? NoContent() : BadRequest("This duel has already started or doesn't exist");
}
