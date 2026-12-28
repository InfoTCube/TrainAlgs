namespace JudgeAPI.DTOs;

/// <summary>One run on the user's own input. Matches the API's DTOs of the same name.</summary>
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

public class RunResultDto
{
    public string? RunId { get; set; }
    public int UserId { get; set; }
    public string? Status { get; set; }
    /// <summary>What the program printed, errors too. After a compilation error: what the compiler said.</summary>
    public string? Output { get; set; }
    public int Time { get; set; }
    public int Memory { get; set; }
}
