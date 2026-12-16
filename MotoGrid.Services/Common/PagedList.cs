namespace MotoGrid.Services.Common;

/// <summary>
/// Paging information without the items - used by the shared pagination view.
/// </summary>
public interface IPagedList
{
    int Page { get; }

    int TotalPages { get; }

    bool HasPrevious { get; }

    bool HasNext { get; }
}

/// <summary>
/// One page of results plus the information needed to show page links.
/// </summary>
public class PagedList<T> : IPagedList
{
    public PagedList(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        this.Items = items;
        this.Page = page;
        this.PageSize = pageSize;
        this.TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalCount { get; }

    public int TotalPages => this.TotalCount == 0 ? 1 : (int)Math.Ceiling(this.TotalCount / (double)this.PageSize);

    public bool HasPrevious => this.Page > 1;

    public bool HasNext => this.Page < this.TotalPages;

    /// <summary>Keeps the page number in the allowed range (1 or more).</summary>
    public static int NormalizePage(int page) => page < 1 ? 1 : page;
}
