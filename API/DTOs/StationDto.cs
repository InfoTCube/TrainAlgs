namespace API.DTOs;
/// <summary>A task on the map of topics.</summary>
public class StationDto
{
    public string? NameTag { get; set; }
    public string? Name { get; set; }
    public List<string> Tags { get; set; } = [];
    public bool Solved { get; set; }
}
