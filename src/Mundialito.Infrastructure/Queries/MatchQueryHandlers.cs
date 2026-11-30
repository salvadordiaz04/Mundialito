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
    private static readonly Dictionary<string, string> Sorts = SortResolver.Map(
        ("scheduledAt", "m.ScheduledAtUtc"), ("status", "m.Status"), ("homeTeam", "ht.Name"), ("awayTeam", "awt.Name"));

    private static readonly Error InvalidStatus = Error.Validation(
        "Filter.InvalidStatus", $"Status must be one of: {string.Join(", ", Enum.GetNames<MatchStatus>())}.");

    public async Task<Result<PagedResponse<MatchDto>>> Handle(GetMatchesQuery query, CancellationToken cancellationToken)
    {
        if (query.Status is not null && !Enum.TryParse<MatchStatus>(query.Status, true, out _))
            return InvalidStatus;
        if (query.DateFrom is not null && query.DateTo is not null && query.DateFrom > query.DateTo)
            return CommonErrors.InvalidDateRange;

        var orderBy = SortResolver.Resolve(query.Page, Sorts, "scheduledAt", "m.Id");
        if (orderBy.IsFailure)
            return orderBy.Error;

        const string where = """
            WHERE (@DateFrom IS NULL OR m.ScheduledAtUtc >= @DateFrom)
              AND (@DateTo IS NULL OR m.ScheduledAtUtc <= @DateTo)
              AND (@TeamId IS NULL OR m.HomeTeamId = @TeamId OR m.AwayTeamId = @TeamId)
              AND (@Status IS NULL OR m.Status = @Status)
            """;

        var sql = $"""
            SELECT COUNT(*) FROM Matches m {where};

            SELECT m.Id, m.HomeTeamId, ht.Name AS HomeTeamName, m.AwayTeamId, awt.Name AS AwayTeamName,
                   m.ScheduledAtUtc, m.Venue, m.Status, m.HomeGoals, m.AwayGoals
            FROM Matches m
            INNER JOIN Teams ht ON ht.Id = m.HomeTeamId
            INNER JOIN Teams awt ON awt.Id = m.AwayTeamId
            {where}
            ORDER BY {orderBy.Value}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var status = query.Status is null ? null : Enum.Parse<MatchStatus>(query.Status, true).ToString();

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            query.DateFrom,
            query.DateTo,
            query.TeamId,
            Status = status,
            query.Page.Offset,
            query.Page.PageSize
        }, cancellationToken: cancellationToken));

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
        const string sql = """
            SELECT m.Id, m.HomeTeamId, ht.Name AS HomeTeamName, m.AwayTeamId, awt.Name AS AwayTeamName,
                   m.ScheduledAtUtc, m.Venue, m.Status, m.HomeGoals, m.AwayGoals
            FROM Matches m
            INNER JOIN Teams ht ON ht.Id = m.HomeTeamId
            INNER JOIN Teams awt ON awt.Id = m.AwayTeamId
            WHERE m.Id = @MatchId;

            SELECT g.PlayerId, p.FirstName + ' ' + p.LastName AS PlayerName, g.TeamId, t.Name AS TeamName, g.Minute
            FROM Goals g
            INNER JOIN Players p ON p.Id = g.PlayerId
            INNER JOIN Teams t ON t.Id = g.TeamId
            WHERE g.MatchId = @MatchId
            ORDER BY g.Minute;
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { query.MatchId }, cancellationToken: cancellationToken));

        var match = await multi.ReadSingleOrDefaultAsync<MatchDto>();
        if (match is null)
            return MatchErrors.NotFound(query.MatchId);

        var goals = (await multi.ReadAsync<MatchGoalDto>()).AsList();
        return new MatchDetailsDto(match, goals);
    }
}
