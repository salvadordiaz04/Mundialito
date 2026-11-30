using System.Data;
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
    private static readonly string[] Sorts = ["lastName", "firstName", "shirtNumber", "position", "goals", "teamName"];

    private static readonly Error InvalidPosition = Error.Validation(
        "Filter.InvalidPosition", $"Position must be one of: {string.Join(", ", Enum.GetNames<PlayerPosition>())}.");

    public async Task<Result<PagedResponse<PlayerDto>>> Handle(GetPlayersQuery query, CancellationToken cancellationToken)
    {
        string? position = null;
        if (query.Position is not null)
        {
            if (!Enum.TryParse<PlayerPosition>(query.Position, true, out var parsed))
                return InvalidPosition;
            position = parsed.ToString();
        }

        var sort = SortResolver.Resolve(query.Page, Sorts, "lastName");
        if (sort.IsFailure)
            return sort.Error;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            StoredProcedures.PlayersGetPaged,
            new
            {
                query.TeamId,
                query.Name,
                Position = position,
                SortBy = sort.Value.Key,
                SortDesc = sort.Value.Descending,
                query.Page.Offset,
                query.Page.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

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
        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var player = await connection.QuerySingleOrDefaultAsync<PlayerDto>(new CommandDefinition(
            StoredProcedures.PlayersGetById,
            new { query.PlayerId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return player is null ? PlayerErrors.NotFound(query.PlayerId) : player;
    }
}
