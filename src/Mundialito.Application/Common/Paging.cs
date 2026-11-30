namespace Mundialito.Application.Common;

public enum SortDirection
{
    Asc,
    Desc
}

/// <summary>Common paging and sorting parameters supported by every GET list endpoint.</summary>
public sealed record PageRequest(int PageNumber, int PageSize, string? SortBy, SortDirection SortDirection)
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    public int Offset => (PageNumber - 1) * PageSize;

    public static PageRequest Create(int? pageNumber, int? pageSize, string? sortBy, string? sortDirection) =>
        new(
            Math.Max(1, pageNumber ?? 1),
            Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize),
            string.IsNullOrWhiteSpace(sortBy) ? null : sortBy.Trim(),
            string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? SortDirection.Desc : SortDirection.Asc);
}

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Data,
    int PageNumber,
    int PageSize,
    int TotalRecords,
    int TotalPages)
{
    public static PagedResponse<T> Create(IReadOnlyList<T> data, PageRequest page, int totalRecords) =>
        new(data, page.PageNumber, page.PageSize, totalRecords,
            totalRecords == 0 ? 0 : (int)Math.Ceiling(totalRecords / (double)page.PageSize));
}
