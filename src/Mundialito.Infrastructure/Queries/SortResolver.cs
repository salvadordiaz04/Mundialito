using Mundialito.Application.Common;
using Mundialito.Domain.Common;

namespace Mundialito.Infrastructure.Queries;

/// <summary>Validated sort: a whitelisted key (lowercase, as the stored procedures expect) and a direction.</summary>
internal sealed record SortSpec(string Key, bool Descending);

/// <summary>
/// Validates the public sortBy value against a whitelist before it reaches a stored procedure.
/// The procedures only sort by known keys (CASE in ORDER BY), so user input never becomes SQL text.
/// </summary>
internal static class SortResolver
{
    public static Result<SortSpec> Resolve(PageRequest page, IReadOnlyCollection<string> allowed, string defaultKey, bool defaultDescending = false)
    {
        if (page.SortBy is null)
            return new SortSpec(defaultKey.ToLowerInvariant(), defaultDescending);

        var key = allowed.FirstOrDefault(a => string.Equals(a, page.SortBy, StringComparison.OrdinalIgnoreCase));
        if (key is null)
            return CommonErrors.InvalidSortField(page.SortBy, allowed);

        return new SortSpec(key.ToLowerInvariant(), page.SortDirection == SortDirection.Desc);
    }
}
