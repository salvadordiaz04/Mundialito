using Mundialito.Domain.Common;

namespace Mundialito.Application.Common;

public static class CommonErrors
{
    public static Error InvalidSortField(string field, IEnumerable<string> allowed) =>
        Error.Validation("Paging.InvalidSortBy", $"Cannot sort by '{field}'. Allowed values: {string.Join(", ", allowed)}.");

    public static readonly Error InvalidDateRange = Error.Validation("Filter.InvalidDateRange", "'dateFrom' must be earlier than or equal to 'dateTo'.");
}
