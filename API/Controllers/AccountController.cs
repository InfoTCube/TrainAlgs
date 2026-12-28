using API.Helpers;
using API.Data;
using API.DTOs;
using API.Entities;
using API.Extensions;
using API.Interfaces;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers;
public class AccountController : BaseApiController
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly EmailSender _emailSender;
    private readonly IConfiguration _config;
    public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, ITokenService tokenService, EmailSender emailSender, IConfiguration config)
    {
        _emailSender = emailSender;
        _config = config;
        _tokenService = tokenService;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterDto registerDto)
    {
        if (await UserExists(registerDto.Username)) return BadRequest("Username is taken");

        var user = registerDto.ToEntity();

        var result = await _userManager.CreateAsync(user, registerDto.Password);
        if (!result.Succeeded) return BadRequest(result.Errors);

        var roleResult = await _userManager.AddToRoleAsync(user, "Member");
        if (!roleResult.Succeeded) return BadRequest(roleResult.Errors);

        await SendConfirmation(user);
        return await ToDto(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login(LoginDto loginDto)
    {
        var user = await _userManager.Users
            .SingleOrDefaultAsync(user => user.UserName == loginDto.Username.ToLower());

        if(user == null) return Unauthorized("Invalid username");

        var result = await _signInManager
            .CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);

        if(!result.Succeeded) return Unauthorized();

        return await ToDto(user);
    }

    /// <summary>Answers the same whether there is such an account or not.</summary>
    [HttpPost("forgotPassword")]
    [EnableRateLimiting(RateLimits.Emails)]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        // One address can have several accounts, the link says which one it is for
        var email = _userManager.NormalizeEmail(dto.Email);
        foreach(var user in await _userManager.Users.Where(user => user.NormalizedEmail == email).ToListAsync())
        {
            var link = Link("reset_password", user, await _userManager.GeneratePasswordResetTokenAsync(user));
            _emailSender.Send(user.Email, "TrainAlgs: new password / nowe hasło",
                $"Set a new password for {user.UserName}:\nUstaw nowe hasło dla {user.UserName}:\n\n{link}\n\n" +
                "The link works for one day. If you didn't ask for it, ignore this email.\nLink działa przez jeden dzień. Jeśli to nie Ty, zignoruj tę wiadomość.");
        }
        return NoContent();
    }

    [HttpPost("resetPassword")]
    public async Task<ActionResult> ResetPassword(ResetPasswordDto dto)
    {
        var user = await _userManager.FindByNameAsync(dto.Username);
        if(user is null) return BadRequest(InvalidLink);

        var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.Password);
        if(result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidToken))) return BadRequest(InvalidLink);
        if(!result.Succeeded) return BadRequest(result.Errors);

        // Whoever got the link owns the address, and may have locked the account by guessing the old password
        user.EmailConfirmed = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        await _userManager.UpdateAsync(user);
        return NoContent();
    }

    [HttpPost("confirmEmail")]
    public async Task<ActionResult> ConfirmEmail(ConfirmEmailDto dto)
    {
        var user = await _userManager.FindByNameAsync(dto.Username);
        if(user is null || !(await _userManager.ConfirmEmailAsync(user, dto.Token)).Succeeded) return BadRequest(InvalidLink);
        return NoContent();
    }

    /// <summary>Sends another link. The answer is true when the address is confirmed already.</summary>
    [Authorize]
    [HttpPost("resendConfirmation")]
    [EnableRateLimiting(RateLimits.Emails)]
    public async Task<ActionResult<bool>> ResendConfirmation()
    {
        var user = await _userManager.FindByNameAsync(User.GetUsername());
        if(user is null) return Unauthorized();
        if(!user.EmailConfirmed) await SendConfirmation(user);
        return user.EmailConfirmed;
    }

    private const string InvalidLink = "This link doesn't work any more. Ask for a new one.";

    private async Task SendConfirmation(AppUser user)
    {
        var link = Link("confirm_email", user, await _userManager.GenerateEmailConfirmationTokenAsync(user));
        _emailSender.Send(user.Email, "TrainAlgs: confirm your email / potwierdź adres e-mail",
            $"Confirm the email address of {user.UserName}:\nPotwierdź adres e-mail konta {user.UserName}:\n\n{link}");
    }

    private string Link(string page, AppUser user, string token) =>
        $"{_config["ClientUrl"]}/{page}?username={Uri.EscapeDataString(user.UserName)}&token={Uri.EscapeDataString(token)}";

    private async Task<UserDto> ToDto(AppUser user) => new()
    {
        Username = user.UserName,
        Token = await _tokenService.CreateToken(user),
        EmailConfirmed = user.EmailConfirmed
    };

    private async Task<bool> UserExists(string username)
    {
        return await _userManager.Users.AnyAsync(name => name.UserName == username.ToLower());
    }
}