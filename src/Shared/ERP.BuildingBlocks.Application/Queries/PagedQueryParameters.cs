namespace ERP.BuildingBlocks.Application.Queries;

/// <summary>Standard pagination/sorting/search parameters (standards/api-standard.md).</summary>
public class PagedQueryParameters
{
    private const int MaxPageSize = 200;

    private int _page = 1;
    private int _pageSize = 20;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => value
        };
    }

    public string? Sort { get; set; }

    public bool Descending { get; set; }

    public string? Keyword { get; set; }
}
