using Mundialito.Application.Common;

namespace Mundialito.Api.Endpoints;

/// <summary>Paging and sorting parameters shared by every list endpoint.</summary>
public record PagingParameters(int? PageNumber, int? PageSize, string? SortBy, string? SortDirection)
{
    public PageRequest ToPageRequest() => PageRequest.Create(PageNumber, PageSize, SortBy, SortDirection);
}
