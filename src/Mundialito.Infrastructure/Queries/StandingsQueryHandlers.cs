using System.Data;
using Dapper;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Standings;
using Mundialito.Domain.Common;
using Mundialito.Domain.Standings;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Queries;

/// <summary>
/// The stored procedure aggregates one row per team (played, won, drawn, lost, goals for/against).
/// Points and ordering come from the domain (<see cref="StandingsCalculator"/>), so the rules live in one place.
/// The result set is bounded by the number of teams, not by the number of matches.
/// </summary>
internal sealed class GetStandingsQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetStandingsQuery, PagedResponse<StandingRow>>
{
    private static readonly string[] Sorts = ["position", "points", "goalDifference", "goalsFor", "teamName"];

    public async Task<Result<PagedResponse<StandingRow>>> Handle(GetStandingsQuery query, CancellationToken cancellationToken)
    {
        var sort = SortResolver.Resolve(query.Page, Sorts, "position");
        if (sort.IsFailure)
            return sort.Error;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var records = await connection.QueryAsync<TeamRecord>(new CommandDefinition(
            StoredProcedures.StandingsGetTeamRecords,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var table = ApplySort(StandingsCalculator.Build(records), sort.Value).ToList();
        var page = table.Skip(query.Page.Offset).Take(query.Page.PageSize).ToList();
        return PagedResponse<StandingRow>.Create(page, query.Page, table.Count);
    }

    private static IEnumerable<StandingRow> ApplySort(IEnumerable<StandingRow> rows, SortSpec sort)
    {
        Func<StandingRow, object> key = sort.Key switch
        {
            "points" => r => r.Points,
            "goaldifference" => r => r.GoalDifference,
            "goalsfor" => r => r.GoalsFor,
            "teamname" => r => r.TeamName,
            _ => r => r.Position
        };

        return sort.Descending
            ? rows.OrderByDescending(key).ThenBy(r => r.Position)
            : rows.OrderBy(key).ThenBy(r => r.Position);
    }
}

internal sealed class GetTopScorersQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetTopScorersQuery, PagedResponse<TopScorerDto>>
{
    private static readonly string[] Sorts = ["goals", "playerName", "teamName"];

    public async Task<Result<PagedResponse<TopScorerDto>>> Handle(GetTopScorersQuery query, CancellationToken cancellationToken)
    {
        // Default: most goals first.
        var sort = SortResolver.Resolve(query.Page, Sorts, "goals", defaultDescending: true);
        if (sort.IsFailure)
            return sort.Error;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            StoredProcedures.TopScorersGetPaged,
            new
            {
                query.TeamId,
                SortBy = sort.Value.Key,
                SortDesc = sort.Value.Descending,
                query.Page.Offset,
                query.Page.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<TopScorerDto>()).AsList();
        return PagedResponse<TopScorerDto>.Create(items, query.Page, total);
    }
}
