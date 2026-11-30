using Microsoft.AspNetCore.Mvc;
using Mundialito.Api.Infrastructure;
using Mundialito.Api.Middleware;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Players;
using Mundialito.Domain.Players;

namespace Mundialito.Api.Endpoints;

public sealed record CreatePlayerRequest(string FirstName, string LastName, int ShirtNumber, PlayerPosition Position);
public sealed record UpdatePlayerRequest(string FirstName, string LastName, int ShirtNumber, PlayerPosition Position);
public sealed record PatchPlayerRequest(string? FirstName, string? LastName, int? ShirtNumber, PlayerPosition? Position);

public static class PlayerEndpoints
{
    public static IEndpointRouteBuilder MapPlayerEndpoints(this IEndpointRouteBuilder app)
    {
        // Players are registered per team.
        app.MapPost("/api/teams/{teamId:guid}/players", async (
            Guid teamId,
            [FromBody] CreatePlayerRequest request,
            ICommandHandler<CreatePlayerCommand, Guid> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new CreatePlayerCommand(teamId, request.FirstName, request.LastName, request.ShirtNumber, request.Position), ct))
                .ToCreated(http, id => $"/api/players/{id}"))
            .RequireIdempotencyKey()
            .WithTags("Players")
            .WithName("CreatePlayer");

        var group = app.MapGroup("/api/players").WithTags("Players");

        group.MapGet("/", async (
            [AsParameters] PagingParameters paging,
            Guid? teamId,
            string? name,
            string? position,
            IQueryHandler<GetPlayersQuery, PagedResponse<PlayerDto>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetPlayersQuery(paging.ToPageRequest(), teamId, name, position), ct)).ToOk(http))
            .WithName("GetPlayers")
            .WithSummary("List players. Filters: teamId, name, position. Sort: lastName, firstName, shirtNumber, position, goals, teamName.");

        group.MapGet("/{playerId:guid}", async (
            Guid playerId,
            IQueryHandler<GetPlayerByIdQuery, PlayerDto> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetPlayerByIdQuery(playerId), ct)).ToOk(http))
            .WithName("GetPlayerById");

        group.MapPut("/{playerId:guid}", async (
            Guid playerId,
            [FromBody] UpdatePlayerRequest request,
            ICommandHandler<UpdatePlayerCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new UpdatePlayerCommand(playerId, request.FirstName, request.LastName, request.ShirtNumber, request.Position), ct))
                .ToNoContent(http))
            .WithName("ReplacePlayer");

        group.MapPatch("/{playerId:guid}", async (
            Guid playerId,
            [FromBody] PatchPlayerRequest request,
            ICommandHandler<PatchPlayerCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new PatchPlayerCommand(playerId, request.FirstName, request.LastName, request.ShirtNumber, request.Position), ct))
                .ToNoContent(http))
            .WithName("PatchPlayer");

        group.MapDelete("/{playerId:guid}", async (
            Guid playerId,
            ICommandHandler<DeletePlayerCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new DeletePlayerCommand(playerId), ct)).ToNoContent(http))
            .WithName("DeletePlayer");

        return app;
    }
}
