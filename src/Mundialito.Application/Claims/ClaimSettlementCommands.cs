using System.Globalization;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Domain.Claims;
using Mundialito.Domain.Common;

namespace Mundialito.Application.Claims;

/// <summary>Pure in-memory calculation: nothing is persisted.</summary>
public sealed record CalculateClaimSettlementCommand(
    string? PolicyNumber,
    string? Coverage,
    decimal ClaimedAmount,
    bool IsPreferredCustomer) : ICommand<ClaimSettlementDto>;

internal sealed class CalculateClaimSettlementCommandHandler
    : ICommandHandler<CalculateClaimSettlementCommand, ClaimSettlementDto>
{
    public Task<Result<ClaimSettlementDto>> Handle(CalculateClaimSettlementCommand command, CancellationToken cancellationToken)
    {
        var settlement = ClaimSettlement.Create(
            command.PolicyNumber,
            command.Coverage,
            command.ClaimedAmount,
            command.IsPreferredCustomer);

        var formattedNetIndemnity = string.Create(CultureInfo.InvariantCulture, $"${settlement.NetIndemnity:N2}");

        var dto = new ClaimSettlementDto(
            settlement.PolicyNumber,
            settlement.Coverage,
            settlement.BaseAmount,
            settlement.Deductible,
            settlement.NetIndemnity,
            formattedNetIndemnity,
            settlement.CalculationDetail);

        return Task.FromResult<Result<ClaimSettlementDto>>(dto);
    }
}
