using Mundialito.Application.Common;
using Mundialito.Domain.Common;

namespace Mundialito.Infrastructure.Queries;

/// <summary>
/// Maps the public sortBy value to a whitelisted SQL expression, so user input never reaches the SQL text.
/// </summary>
internal static class SortResolver
{
    public static Result<string> Resolve(PageRequest page, IReadOnlyDictionary<string, string> allowed, string defaultKey, string tieBreaker)
    {
        var key = page.SortBy ?? defaultKey;
        if (!allowed.TryGetValue(key, out var column))
            return Result.Failure<string>(CommonErrors.InvalidSortField(key, allowed.Keys));

        var direction = page.SortDirection == SortDirection.Desc ? "DESC" : "ASC";
        return Result.Success($"{column} {direction}, {tieBreaker}");
    }

    public static Dictionary<string, string> Map(params (string Key, string Column)[] entries) =>
        entries.ToDictionary(e => e.Key, e => e.Column, StringComparer.OrdinalIgnoreCase);
}
