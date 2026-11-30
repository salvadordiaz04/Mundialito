using Microsoft.AspNetCore.Mvc;
using Mundialito.Api.Infrastructure;
using Mundialito.Api.Middleware;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Players;
using Mundialito.Application.Teams;

namespace Mundialito.Api.Endpoints;

public sealed record CreateTeamRequest(string Name, string? City);
public sealed record UpdateTeamRequest(string Name, string? City);
public sealed record PatchTeamRequest(string? Name, string? City);

public static class TeamEndpoints
{
    public static IEndpointRouteBuilder MapTeamEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/teams").WithTags("Teams");

        group.MapGet("/", async (
            [AsParameters] PagingParameters paging,
            string? name,
            string? city,
            IQueryHandler<GetTeamsQuery, PagedResponse<TeamDto>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetTeamsQuery(paging.ToPageRequest(), name, city), ct)).ToOk(http))
            .WithName("GetTeams")
            .WithSummary("List teams. Filters: name, city. Sort: name, city, createdAt, playerCount.");

        group.MapGet("/{teamId:guid}", async (
            Guid teamId,
            IQueryHandler<GetTeamByIdQuery, TeamDto> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetTeamByIdQuery(teamId), ct)).ToOk(http))
            .WithName("GetTeamById");

        group.MapGet("/{teamId:guid}/players", async (
            Guid teamId,
            [AsParameters] PagingParameters paging,
            string? name,
            string? position,
            IQueryHandler<GetPlayersQuery, PagedResponse<PlayerDto>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetPlayersQuery(paging.ToPageRequest(), teamId, name, position), ct)).ToOk(http))
            .WithName("GetTeamPlayers");

        group.MapPost("/", async (
            [FromBody] CreateTeamRequest request,
            ICommandHandler<CreateTeamCommand, Guid> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new CreateTeamCommand(request.Name, request.City), ct))
                .ToCreated(http, id => $"/api/teams/{id}"))
            .RequireIdempotencyKey()
            .WithName("CreateTeam");

        group.MapPut("/{teamId:guid}", async (
            Guid teamId,
            [FromBody] UpdateTeamRequest request,
            ICommandHandler<UpdateTeamCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new UpdateTeamCommand(teamId, request.Name, request.City), ct)).ToNoContent(http))
            .WithName("ReplaceTeam");

        group.MapPatch("/{teamId:guid}", async (
            Guid teamId,
            [FromBody] PatchTeamRequest request,
            ICommandHandler<PatchTeamCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new PatchTeamCommand(teamId, request.Name, request.City), ct)).ToNoContent(http))
            .WithName("PatchTeam");

        group.MapDelete("/{teamId:guid}", async (
            Guid teamId,
            ICommandHandler<DeleteTeamCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new DeleteTeamCommand(teamId), ct)).ToNoContent(http))
            .WithName("DeleteTeam");

        return app;
    }
}
