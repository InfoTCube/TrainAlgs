namespace API.DTOs;
/// <summary>A task or a competition on its author's list.</summary>
public class OwnItemDto
{
    /// <summary>Name tag of a task, id of a competition.</summary>
    public string? Id { get; set; }
    public string? Name { get; set; }
    public bool Verified { get; set; }
    /// <summary>Set when a moderator sent it back. Saving it again clears the comment and puts it back in the queue.</summary>
    public string? ReviewComment { get; set; }
}
