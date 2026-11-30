using Mundialito.Api.Infrastructure;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Application.Standings;
using Mundialito.Domain.Standings;

namespace Mundialito.Api.Endpoints;

public static class StandingsEndpoints
{
    public static IEndpointRouteBuilder MapStandingsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/standings", async (
            [AsParameters] PagingParameters paging,
            IQueryHandler<GetStandingsQuery, PagedResponse<StandingRow>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetStandingsQuery(paging.ToPageRequest()), ct)).ToOk(http))
            .WithTags("Tournament")
            .WithName("GetStandings")
            .WithSummary("Standings ordered by points, goal difference and goals for. Sort: position, points, goalDifference, goalsFor, teamName.");

        app.MapGet("/api/top-scorers", async (
            [AsParameters] PagingParameters paging,
            Guid? teamId,
            IQueryHandler<GetTopScorersQuery, PagedResponse<TopScorerDto>> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(new GetTopScorersQuery(paging.ToPageRequest(), teamId), ct)).ToOk(http))
            .WithTags("Tournament")
            .WithName("GetTopScorers")
            .WithSummary("Top scorers. Filter: teamId. Sort: goals (default desc), playerName, teamName.");

        return app;
    }
}
