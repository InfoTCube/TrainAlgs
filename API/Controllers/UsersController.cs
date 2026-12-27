using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;
public class UsersController : BaseApiController
{
    private readonly IUnitOfWork _unitOfWork;
    public UsersController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    [HttpGet("{username}")]
    public async Task<ActionResult<MemberDto>> GetUser(string username)
    {
        var member = await _unitOfWork.UserRepository.GetMemberAsync(username);
        return member is null ? NotFound("This user doesn't exist!") : Ok(member);
    }

    [Authorize]
    [HttpPut]
    public async Task<ActionResult> UpdateUser(MemberUpdateDto memberUpdateDto)
    {
        var user = await _unitOfWork.UserRepository.GetUserByUsernameAsync(User.GetUsername());

        user.Country = memberUpdateDto.Country;
        user.Description = memberUpdateDto.Description;

        _unitOfWork.UserRepository.Update(user);

        if (await _unitOfWork.Complete()) return NoContent();

        return BadRequest("Failed to update user");
    }

    [HttpGet("search/{searchText}")]
    public async Task<ActionResult<IEnumerable<SearchedMemberDto>>> SearchForUsers(string searchText, [FromQuery] ElementParams elementParams)
    {
        var users = await _unitOfWork.UserRepository.SearchForMemberAsync(elementParams, searchText);
        Response.AddPaginationHeader(users.CurrentPage, users.PageSize, users.TotalCount, users.TotalPages);

        return Ok(users);
    }
    
}