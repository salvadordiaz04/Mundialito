using Dapper;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Teams;
using Mundialito.Domain.Common;
using Mundialito.Domain.Teams;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Queries;

internal sealed class GetTeamsQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetTeamsQuery, PagedResponse<TeamDto>>
{
    private static readonly Dictionary<string, string> Sorts = SortResolver.Map(
        ("name", "t.Name"), ("city", "t.City"), ("createdAt", "t.CreatedAtUtc"), ("playerCount", "PlayerCount"));

    public async Task<Result<PagedResponse<TeamDto>>> Handle(GetTeamsQuery query, CancellationToken cancellationToken)
    {
        var orderBy = SortResolver.Resolve(query.Page, Sorts, "name", "t.Id");
        if (orderBy.IsFailure)
            return orderBy.Error;

        var sql = $"""
            SELECT COUNT(*)
            FROM Teams t
            WHERE (@Name IS NULL OR t.Name LIKE '%' + @Name + '%')
              AND (@City IS NULL OR t.City LIKE '%' + @City + '%');

            SELECT t.Id, t.Name, t.City,
                   (SELECT COUNT(*) FROM Players p WHERE p.TeamId = t.Id) AS PlayerCount,
                   t.CreatedAtUtc
            FROM Teams t
            WHERE (@Name IS NULL OR t.Name LIKE '%' + @Name + '%')
              AND (@City IS NULL OR t.City LIKE '%' + @City + '%')
            ORDER BY {orderBy.Value}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            query.Name,
            query.City,
            query.Page.Offset,
            query.Page.PageSize
        }, cancellationToken: cancellationToken));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<TeamDto>()).AsList();
        return PagedResponse<TeamDto>.Create(items, query.Page, total);
    }
}

internal sealed class GetTeamByIdQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetTeamByIdQuery, TeamDto>
{
    public async Task<Result<TeamDto>> Handle(GetTeamByIdQuery query, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT t.Id, t.Name, t.City,
                   (SELECT COUNT(*) FROM Players p WHERE p.TeamId = t.Id) AS PlayerCount,
                   t.CreatedAtUtc
            FROM Teams t
            WHERE t.Id = @TeamId
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var team = await connection.QuerySingleOrDefaultAsync<TeamDto>(
            new CommandDefinition(sql, new { query.TeamId }, cancellationToken: cancellationToken));

        return team is null ? TeamErrors.NotFound(query.TeamId) : team;
    }
}
