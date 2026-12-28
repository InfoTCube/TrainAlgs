using System.ComponentModel.DataAnnotations;

namespace API.DTOs;
/// <summary>What the author has to improve.</summary>
public class ReviewDto
{
    [Required]
    [StringLength(2000, ErrorMessage = "Comment can be at most 2000 characters long")]
    public string? Comment { get; set; }
}
