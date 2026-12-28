using System.ComponentModel.DataAnnotations;

namespace API.DTOs;
public class ForgotPasswordDto
{
    [Required]
    [EmailAddress]
    public string? Email { get; set; }
}

public class ConfirmEmailDto
{
    [Required]
    public string? Username { get; set; }
    [Required]
    public string? Token { get; set; }
}

public class ResetPasswordDto : ConfirmEmailDto
{
    [Required]
    [StringLength(32, ErrorMessage = "Password must be between 7 and 32 characters", MinimumLength = 7)]
    public string? Password { get; set; }
}
