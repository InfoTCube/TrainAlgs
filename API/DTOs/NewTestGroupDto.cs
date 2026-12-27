using System.ComponentModel.DataAnnotations;
namespace API.DTOs;
public class NewTestGroupDto
{
    public int Number { get; set; }
    public int Points { get; set; }
    [Required]
    [MinLength(1, ErrorMessage = "Test group needs at least one test")]
    public ICollection<NewTestDto>? Tests { get; set; }
}