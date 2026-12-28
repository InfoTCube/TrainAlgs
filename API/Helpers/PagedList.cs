using Microsoft.EntityFrameworkCore;

namespace API.Helpers;
public class PagedList<T> : List<T>
{
    private const int DefaultPageSize = 25;
    private const int MaxPageSize = 50;

    public PagedList(IEnumerable<T> items,  int count, int pageNumber, int pageSize)
    {
        CurrentPage = pageNumber;
        TotalPages = (int) Math.Ceiling(count/(double) pageSize);
        PageSize = pageSize;
        TotalCount = count;
        AddRange(items);
    }

    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    public static async Task<PagedList<T>> CreateAsync(IQueryable<T> source, ElementParams page)
    {
        var pageNumber = Math.Max(1, page.PageNumber ?? 1);
        var pageSize = Math.Clamp(page.PageSize ?? DefaultPageSize, 1, MaxPageSize);
        var count = await source.CountAsync();
        var items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedList<T>(items, count, pageNumber, pageSize);
    }
}