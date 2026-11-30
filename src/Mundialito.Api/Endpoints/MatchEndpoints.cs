using Microsoft.AspNetCore.Mvc;
using Mundialito.Api.Infrastructure;
using Mundialito.Api.Middleware;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Matches;

namespace Mundialito.Api.Endpoints;

public sealed record ScheduleMatchRequest(Guid HomeTeamId, Guid AwayTeamId, DateTime ScheduledAtUtc, string? Venue);
public sealed record PatchMatchRequest(DateTime? ScheduledAtUtc, string? Venue);
public sealed record RegisterResultRequest(int HomeGoals, int AwayGoals, IReadOnlyCollection<GoalInput>? Goals);

public static class MatchEndpoints
{
    public static IEndpointRouteBuilder MapMatchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/matches").WithTags("Matches");

        group.MapGet("/", async (
            [AsParameters] PagingParameters paging,
            DateTime? dateFrom,
            DateTime? dateTo,
            Guid? teamId,
            string? status,
            IQueryHandler<GetMatchesQuery, PagedResponse<MatchDto>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetMatchesQuery(paging.ToPageRequest(), dateFrom, dateTo, teamId, status), ct)).ToOk(http))
            .WithName("GetMatches")
            .WithSummary("List matches. Filters: dateFrom, dateTo, teamId, status (Scheduled|Finished). Sort: scheduledAt, status, homeTeam, awayTeam.");

        group.MapGet("/{matchId:guid}", async (
            Guid matchId,
            IQueryHandler<GetMatchByIdQuery, MatchDetailsDto> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetMatchByIdQuery(matchId), ct)).ToOk(http))
            .WithName("GetMatchById");

        group.MapPost("/", async (
            [FromBody] ScheduleMatchRequest request,
            ICommandHandler<ScheduleMatchCommand, Guid> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new ScheduleMatchCommand(request.HomeTeamId, request.AwayTeamId, request.ScheduledAtUtc, request.Venue), ct))
                .ToCreated(http, id => $"/api/matches/{id}"))
            .RequireIdempotencyKey()
            .WithName("ScheduleMatch");

        group.MapPost("/{matchId:guid}/result", async (
            Guid matchId,
            [FromBody] RegisterResultRequest request,
            ICommandHandler<RegisterMatchResultCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
        {
            var result = await handler.Handle(
                new RegisterMatchResultCommand(matchId, request.HomeGoals, request.AwayGoals, request.Goals ?? []), ct);
            return result.IsSuccess
                ? TypedResults.Ok(new { matchId, request.HomeGoals, request.AwayGoals, status = "Finished" })
                : result.Error.ToProblem(http);
        })
            .RequireIdempotencyKey()
            .WithName("RegisterMatchResult");

        group.MapPatch("/{matchId:guid}", async (
            Guid matchId,
            [FromBody] PatchMatchRequest request,
            ICommandHandler<RescheduleMatchCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new RescheduleMatchCommand(matchId, request.ScheduledAtUtc, request.Venue), ct)).ToNoContent(http))
            .WithName("RescheduleMatch");

        group.MapDelete("/{matchId:guid}", async (
            Guid matchId,
            ICommandHandler<DeleteMatchCommand> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new DeleteMatchCommand(matchId), ct)).ToNoContent(http))
            .WithName("DeleteMatch");

        return app;
    }
}
