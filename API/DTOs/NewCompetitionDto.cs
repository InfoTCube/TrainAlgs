using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace API.DTOs;
public class NewCompetitionDto : IValidatableObject
{
    [Required]
    [StringLength(50, ErrorMessage = "Competition name must be between 3 and 50 characters", MinimumLength = 3)]
    public string? Name { get; set; }
    [Required]
    [StringLength(10_000, ErrorMessage = "Description can be at most 10000 characters long")]
    public string? Description { get; set; }
    [Required]
    [MinLength(1, ErrorMessage = "Competition needs at least one task")]
    [MaxLength(20, ErrorMessage = "Competition can have at most 20 tasks")]
    public List<NewTaskDto>? Tasks { get; set; }
    [Range(1, 100, ErrorMessage = "Submissions limit must be between 1 and 100")]
    public int SubmissionsLimit { get; set; }
    [JsonRequired]
    public DateTime StartDate { get; set; }
    [JsonRequired]
    public DateTime EndDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.ToUniversalTime() <= DateTime.UtcNow) yield return new ValidationResult("Competition must start in the future", [nameof(StartDate)]);
        if (EndDate <= StartDate) yield return new ValidationResult("Competition must end after it starts", [nameof(EndDate)]);
    }
}
