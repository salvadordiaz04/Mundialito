using System.Data;
using Dapper;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Matches;
using Mundialito.Domain.Common;
using Mundialito.Domain.Matches;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Queries;

internal sealed class GetMatchesQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetMatchesQuery, PagedResponse<MatchDto>>
{
    private static readonly string[] Sorts = ["scheduledAt", "status", "homeTeam", "awayTeam"];

    private static readonly Error InvalidStatus = Error.Validation(
        "Filter.InvalidStatus", $"Status must be one of: {string.Join(", ", Enum.GetNames<MatchStatus>())}.");

    public async Task<Result<PagedResponse<MatchDto>>> Handle(GetMatchesQuery query, CancellationToken cancellationToken)
    {
        string? status = null;
        if (query.Status is not null)
        {
            if (!Enum.TryParse<MatchStatus>(query.Status, true, out var parsed))
                return InvalidStatus;
            status = parsed.ToString();
        }
        if (query.DateFrom is not null && query.DateTo is not null && query.DateFrom > query.DateTo)
            return CommonErrors.InvalidDateRange;

        var sort = SortResolver.Resolve(query.Page, Sorts, "scheduledAt");
        if (sort.IsFailure)
            return sort.Error;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            StoredProcedures.MatchesGetPaged,
            new
            {
                query.DateFrom,
                query.DateTo,
                query.TeamId,
                Status = status,
                SortBy = sort.Value.Key,
                SortDesc = sort.Value.Descending,
                query.Page.Offset,
                query.Page.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<MatchDto>()).AsList();
        return PagedResponse<MatchDto>.Create(items, query.Page, total);
    }
}

internal sealed class GetMatchByIdQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetMatchByIdQuery, MatchDetailsDto>
{
    public async Task<Result<MatchDetailsDto>> Handle(GetMatchByIdQuery query, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            StoredProcedures.MatchesGetById,
            new { query.MatchId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var match = await multi.ReadSingleOrDefaultAsync<MatchDto>();
        if (match is null)
            return MatchErrors.NotFound(query.MatchId);

        var goals = (await multi.ReadAsync<MatchGoalDto>()).AsList();
        return new MatchDetailsDto(match, goals);
    }
}
