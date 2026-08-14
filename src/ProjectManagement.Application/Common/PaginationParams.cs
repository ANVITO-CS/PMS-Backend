namespace ProjectManagement.Application.Common;

public class PaginationParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    public int PageNumber { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : (value < 1 ? 10 : value);
    }

    // Free-text search
    public string? Search { get; set; }

    // Column to sort by (e.g. "name", "startDate", "status")
    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }
}
