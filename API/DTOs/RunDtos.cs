using System.ComponentModel.DataAnnotations;

namespace API.DTOs;

public class NewRunDto
{
    /// <summary>Made up by the client, to tell its runs apart.</summary>
    [Required]
    [StringLength(40)]
    public string? RunId { get; set; }
    [Required]
    [StringLength(100_000, ErrorMessage = "Code can be at most 100000 characters long")]
    public string? Code { get; set; }
    [Required]
    [AllowedValues("C++", "C#", "PYTHON", ErrorMessage = "This language is not supported")]
    public string? Language { get; set; }
    [StringLength(100_000, ErrorMessage = "Input can be at most 100000 characters long")]
    public string? Input { get; set; }
    [Required]
    public string? AlgTaskTag { get; set; }
}

/// <summary>Sent to the judge. Matches JudgeAPI's RunJobDto.</summary>
public class RunJobDto
{
    public string? RunId { get; set; }
    public int UserId { get; set; }
    public string? Language { get; set; }
    public string? Code { get; set; }
    public string? Input { get; set; }
    public int TimeLimit { get; set; }
    public int MemoryLimit { get; set; }
}

/// <summary>Received from the judge and passed on to the user. Matches JudgeAPI's RunResultDto.</summary>
public class RunResultDto
{
    public string? RunId { get; set; }
    public int UserId { get; set; }
    public string? Status { get; set; }
    public string? Output { get; set; }
    public int Time { get; set; }
    public int Memory { get; set; }
}
