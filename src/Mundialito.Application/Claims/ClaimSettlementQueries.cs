namespace Mundialito.Application.Claims;

public sealed record ClaimSettlementDto(
    string PolicyNumber,
    string Coverage,
    decimal BaseAmount,
    decimal Deductible,
    decimal NetIndemnity,
    string FormattedNetIndemnity,
    string CalculationDetail);
