using System.ComponentModel.DataAnnotations;

namespace API.DTOs;
public class NewTaskDto : IValidatableObject
{
    /// <summary>The client translates them, see client/src/app/tags.ts.</summary>
    public static readonly string[] AllTags =
        ["implementation", "math", "greedy", "dp", "graphs", "trees", "strings", "sorting", "binary-search", "data-structures", "geometry", "recursion"];

    [Required]
    [StringLength(50, ErrorMessage = "Task name must be between 3 and 50 characters", MinimumLength = 3)]
    public string? Name { get; set; }
    [Required]
    public string? Content { get; set; }
    [Required]
    public List<string>? Tags { get; set; } = [];
    [Range(100, 10_000, ErrorMessage = "Time limit must be between 100 and 10000 ms")]
    public int TimeLimit { get; set; }
    [Range(16, 512, ErrorMessage = "Memory limit must be between 16 and 512 MB")]
    public int MemoryLimit { get; set; }
    [Required]
    [MinLength(1, ErrorMessage = "Task needs at least one test group")]
    public ICollection<NewTestGroupDto>? TestGroups { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags!.Except(AllTags).Any()) yield return new ValidationResult("Unknown tag", [nameof(Tags)]);
    }
}