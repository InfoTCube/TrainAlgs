using System.ComponentModel.DataAnnotations;
namespace API.DTOs;
public class NewSolutionDto
{
    [Required]
    [StringLength(100_000, ErrorMessage = "Code can be at most 100000 characters long")]
    public string? Code { get; set; }
    [Required]
    [AllowedValues("C++", "C#", "PYTHON", ErrorMessage = "This language is not supported")]
    public string? Language { get; set; }
    [Required]
    public string? AlgTaskTag { get; set; }
}