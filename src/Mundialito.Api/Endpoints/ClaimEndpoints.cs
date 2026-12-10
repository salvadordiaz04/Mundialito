using Microsoft.AspNetCore.Mvc;
using Mundialito.Api.Infrastructure;
using Mundialito.Api.Middleware;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Claims;

namespace Mundialito.Api.Endpoints;

public sealed record LiquidateClaimRequest(string? PolicyNumber, string? Coverage, decimal ClaimedAmount, bool IsPreferredCustomer);

public static class ClaimEndpoints
{
    public static IEndpointRouteBuilder MapClaimEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/claims").WithTags("Claims");

        group.MapPost("/liquidate", async (
            [FromBody] LiquidateClaimRequest request,
            ICommandHandler<CalculateClaimSettlementCommand, ClaimSettlementDto> handler,
            HttpContext http,
            CancellationToken ct) =>
            (await handler.Handle(
                new CalculateClaimSettlementCommand(
                    request.PolicyNumber,
                    request.Coverage,
                    request.ClaimedAmount,
                    request.IsPreferredCustomer), ct)).ToOk(http))
            .WithName("LiquidateClaim")
            .WithSummary("Calculates a claim settlement in memory (deductible and net indemnity). Nothing is persisted.");

        return app;
    }
}
