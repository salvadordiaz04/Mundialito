using System.Data;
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
    private static readonly string[] Sorts = ["name", "city", "createdAt", "playerCount"];

    public async Task<Result<PagedResponse<TeamDto>>> Handle(GetTeamsQuery query, CancellationToken cancellationToken)
    {
        var sort = SortResolver.Resolve(query.Page, Sorts, "name");
        if (sort.IsFailure)
            return sort.Error;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        await using var multi = await connection.QueryMultipleAsync(new CommandDefinition(
            StoredProcedures.TeamsGetPaged,
            new
            {
                query.Name,
                query.City,
                SortBy = sort.Value.Key,
                SortDesc = sort.Value.Descending,
                query.Page.Offset,
                query.Page.PageSize
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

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
        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        var team = await connection.QuerySingleOrDefaultAsync<TeamDto>(new CommandDefinition(
            StoredProcedures.TeamsGetById,
            new { query.TeamId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return team is null ? TeamErrors.NotFound(query.TeamId) : team;
    }
}
