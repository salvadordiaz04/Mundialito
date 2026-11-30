using Dapper;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Standings;
using Mundialito.Domain.Common;
using Mundialito.Domain.Standings;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Queries;

/// <summary>
/// SQL aggregates one row per team (played, won, drawn, lost, goals for/against) in a single query.
/// Points and ordering come from the domain (<see cref="StandingsCalculator"/>), so the rules live in one place.
/// The result set is bounded by the number of teams, not by the number of matches.
/// </summary>
internal sealed class GetStandingsQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetStandingsQuery, PagedResponse<StandingRow>>
{
    private static readonly string[] AllowedSorts = ["position", "points", "goalDifference", "goalsFor", "teamName"];

    public async Task<Result<PagedResponse<StandingRow>>> Handle(GetStandingsQuery query, CancellationToken cancellationToken)
    {
        var sortBy = query.Page.SortBy ?? "position";
        if (!AllowedSorts.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            return CommonErrors.InvalidSortField(sortBy, AllowedSorts);

        const string sql = """
            WITH Results AS (
                SELECT HomeTeamId AS TeamId, HomeGoals AS GoalsFor, AwayGoals AS GoalsAgainst
                FROM Matches WHERE Status = 'Finished'
                UNION ALL
                SELECT AwayTeamId, AwayGoals, HomeGoals
                FROM Matches WHERE Status = 'Finished'
            )
            SELECT t.Id AS TeamId,
                   t.Name AS TeamName,
                   COUNT(r.TeamId) AS Played,
                   ISNULL(SUM(CASE WHEN r.GoalsFor > r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Won,
                   ISNULL(SUM(CASE WHEN r.GoalsFor = r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Drawn,
                   ISNULL(SUM(CASE WHEN r.GoalsFor < r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Lost,
                   ISNULL(SUM(r.GoalsFor), 0) AS GoalsFor,
                   ISNULL(SUM(r.GoalsAgainst), 0) AS GoalsAgainst
            FROM Teams t
            LEFT JOIN Results r ON r.TeamId = t.Id
            GROUP BY t.Id, t.Name;
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var records = await connection.QueryAsync<TeamRecord>(new CommandDefinition(sql, cancellationToken: cancellationToken));

        IEnumerable<StandingRow> table = StandingsCalculator.Build(records);
        table = ApplySort(table, sortBy, query.Page.SortDirection);

        var all = table.ToList();
        var page = all.Skip(query.Page.Offset).Take(query.Page.PageSize).ToList();
        return PagedResponse<StandingRow>.Create(page, query.Page, all.Count);
    }

    private static IEnumerable<StandingRow> ApplySort(IEnumerable<StandingRow> rows, string sortBy, SortDirection direction)
    {
        // "position" asc is the natural table order; every other field defaults to the requested direction.
        Func<StandingRow, object> key = sortBy.ToLowerInvariant() switch
        {
            "points" => r => r.Points,
            "goaldifference" => r => r.GoalDifference,
            "goalsfor" => r => r.GoalsFor,
            "teamname" => r => r.TeamName,
            _ => r => r.Position
        };

        return direction == SortDirection.Desc
            ? rows.OrderByDescending(key).ThenBy(r => r.Position)
            : rows.OrderBy(key).ThenBy(r => r.Position);
    }
}

internal sealed class GetTopScorersQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetTopScorersQuery, PagedResponse<TopScorerDto>>
{
    private static readonly Dictionary<string, string> Sorts = SortResolver.Map(
        ("goals", "Goals"), ("playerName", "PlayerName"), ("teamName", "TeamName"));

    public async Task<Result<PagedResponse<TopScorerDto>>> Handle(GetTopScorersQuery query, CancellationToken cancellationToken)
    {
        // Default: most goals first.
        var page = query.Page.SortBy is null
            ? query.Page with { SortBy = "goals", SortDirection = SortDirection.Desc }
            : query.Page;

        var orderBy = SortResolver.Resolve(page, Sorts, "goals", "PlayerName");
        if (orderBy.IsFailure)
            return orderBy.Error;

        var sql = $"""
            SELECT COUNT(DISTINCT g.PlayerId)
            FROM Goals g
            WHERE (@TeamId IS NULL OR g.TeamId = @TeamId);

            SELECT CAST(RANK() OVER (ORDER BY COUNT(g.Id) DESC) AS int) AS [Rank],
                   p.Id AS PlayerId,
                   p.FirstName + ' ' + p.LastName AS PlayerName,
                   t.Id AS TeamId,
                   t.Name AS TeamName,
                   COUNT(g.Id) AS Goals
            FROM Goals g
            INNER JOIN Players p ON p.Id = g.PlayerId
            INNER JOIN Teams t ON t.Id = g.TeamId
            WHERE (@TeamId IS NULL OR g.TeamId = @TeamId)
            GROUP BY p.Id, p.FirstName, p.LastName, t.Id, t.Name
            ORDER BY {orderBy.Value}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            query.TeamId,
            page.Offset,
            page.PageSize
        }, cancellationToken: cancellationToken));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<TopScorerDto>()).AsList();
        return PagedResponse<TopScorerDto>.Create(items, page, total);
    }
}
