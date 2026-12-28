namespace API.Helpers;
/// <summary>Which part of a list to return. PagedList fills in what is missing and keeps the numbers in range.</summary>
public class ElementParams
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
}
