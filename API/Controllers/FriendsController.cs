using API.DTOs;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[Authorize]
public class FriendsController(Friends friends, IUnitOfWork unitOfWork) : BaseApiController
{
    private const string NoUser = "This user doesn't exist!";

    [HttpGet]
    public async Task<ActionResult<FriendsDto>> Get() => await friends.GetAsync(User.GetUserId());

    [HttpPut("{username}")]
    [EnableRateLimiting(RateLimits.Invitations)]
    public async Task<ActionResult> Add(string username)
    {
        var other = await unitOfWork.UserRepository.GetUserByUsernameAsync(username);
        if(other is null) return NotFound(NoUser);
        if(other.Id == User.GetUserId()) return BadRequest("You can't be your own friend here");
        await friends.AddAsync(User.GetUserId(), other.Id);
        return NoContent();
    }

    [HttpDelete("{username}")]
    public async Task<ActionResult> Remove(string username)
    {
        var other = await unitOfWork.UserRepository.GetUserByUsernameAsync(username);
        if(other is null) return NotFound(NoUser);
        await friends.RemoveAsync(User.GetUserId(), other.Id);
        return NoContent();
    }
}
