using Dapper;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Players;
using Mundialito.Domain.Common;
using Mundialito.Domain.Players;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Queries;

internal sealed class GetPlayersQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetPlayersQuery, PagedResponse<PlayerDto>>
{
    private static readonly Dictionary<string, string> Sorts = SortResolver.Map(
        ("lastName", "p.LastName"), ("firstName", "p.FirstName"), ("shirtNumber", "p.ShirtNumber"),
        ("position", "p.Position"), ("goals", "Goals"), ("teamName", "t.Name"));

    private static readonly Error InvalidPosition = Error.Validation(
        "Filter.InvalidPosition", $"Position must be one of: {string.Join(", ", Enum.GetNames<PlayerPosition>())}.");

    public async Task<Result<PagedResponse<PlayerDto>>> Handle(GetPlayersQuery query, CancellationToken cancellationToken)
    {
        if (query.Position is not null && !Enum.TryParse<PlayerPosition>(query.Position, true, out _))
            return InvalidPosition;

        var orderBy = SortResolver.Resolve(query.Page, Sorts, "lastName", "p.Id");
        if (orderBy.IsFailure)
            return orderBy.Error;

        const string where = """
            WHERE (@TeamId IS NULL OR p.TeamId = @TeamId)
              AND (@Name IS NULL OR p.FirstName LIKE '%' + @Name + '%' OR p.LastName LIKE '%' + @Name + '%')
              AND (@Position IS NULL OR p.Position = @Position)
            """;

        var sql = $"""
            SELECT COUNT(*) FROM Players p {where};

            SELECT p.Id, p.TeamId, t.Name AS TeamName, p.FirstName, p.LastName, p.ShirtNumber, p.Position,
                   (SELECT COUNT(*) FROM Goals g WHERE g.PlayerId = p.Id) AS Goals
            FROM Players p
            INNER JOIN Teams t ON t.Id = p.TeamId
            {where}
            ORDER BY {orderBy.Value}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        var position = query.Position is null ? null : Enum.Parse<PlayerPosition>(query.Position, true).ToString();

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(sql, new
        {
            query.TeamId,
            query.Name,
            Position = position,
            query.Page.Offset,
            query.Page.PageSize
        }, cancellationToken: cancellationToken));

        var total = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<PlayerDto>()).AsList();
        return PagedResponse<PlayerDto>.Create(items, query.Page, total);
    }
}

internal sealed class GetPlayerByIdQueryHandler(ISqlConnectionFactory connections)
    : IQueryHandler<GetPlayerByIdQuery, PlayerDto>
{
    public async Task<Result<PlayerDto>> Handle(GetPlayerByIdQuery query, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT p.Id, p.TeamId, t.Name AS TeamName, p.FirstName, p.LastName, p.ShirtNumber, p.Position,
                   (SELECT COUNT(*) FROM Goals g WHERE g.PlayerId = p.Id) AS Goals
            FROM Players p
            INNER JOIN Teams t ON t.Id = p.TeamId
            WHERE p.Id = @PlayerId
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var player = await connection.QuerySingleOrDefaultAsync<PlayerDto>(
            new CommandDefinition(sql, new { query.PlayerId }, cancellationToken: cancellationToken));

        return player is null ? PlayerErrors.NotFound(query.PlayerId) : player;
    }
}
