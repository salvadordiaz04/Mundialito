using System.Globalization;

namespace Mundialito.Domain.Claims;

/// <summary>
/// Result of settling an insurance claim. Pure in-memory calculation ported from the legacy
/// claim settlement form; behavior parity with the legacy code takes priority over cleanup.
/// </summary>
public sealed class ClaimSettlement
{
    public const string DefaultCoverage = "Terceros";
    public const string ComprehensiveCoverage = "Amplia";
    public const string LimitedCoverage = "Limitada";
    public const string HistoricalPolicyPrefix = "POL-HIST-";

    private const decimal ComprehensiveDeductibleRate = 0.10m;
    private const decimal LimitedDeductibleRate = 0.15m;
    private const decimal DefaultDeductibleRate = 0.20m;
    private const decimal MinimumDeductible = 250.00m;
    private const decimal PreferredCustomerMinimumDeductible = 100.00m;
    private const decimal PreferredCustomerDeductibleFactor = 0.9m;
    private const decimal HistoricalDeductibleFactor = 0.5m;
    private const decimal HistoricalReductionThreshold = 2500.00m;
    private const int CurrencyDecimals = 2;

    private ClaimSettlement(
        string policyNumber,
        string coverage,
        decimal baseAmount,
        decimal deductible,
        decimal netIndemnity,
        string calculationDetail)
    {
        PolicyNumber = policyNumber;
        Coverage = coverage;
        BaseAmount = baseAmount;
        Deductible = deductible;
        NetIndemnity = netIndemnity;
        CalculationDetail = calculationDetail;
    }

    private ClaimSettlement() { }

    public string PolicyNumber { get; private set; } = string.Empty;
    public string Coverage { get; private set; } = DefaultCoverage;
    public decimal BaseAmount { get; private set; }
    public decimal Deductible { get; private set; }
    public decimal NetIndemnity { get; private set; }
    public string CalculationDetail { get; private set; } = string.Empty;

    public static ClaimSettlement Create(string? policyNumber, string? coverage, decimal claimedAmount, bool isPreferredCustomer)
    {
        var normalizedPolicyNumber = (policyNumber ?? string.Empty).Trim().ToUpperInvariant();
        var normalizedCoverage = (coverage ?? DefaultCoverage).Trim();
        var claimed = claimedAmount < 0m ? 0m : claimedAmount;

        var isHistoricalComprehensive =
            normalizedPolicyNumber.StartsWith(HistoricalPolicyPrefix, StringComparison.Ordinal) &&
            normalizedCoverage.Equals(ComprehensiveCoverage, StringComparison.OrdinalIgnoreCase);

        // Legacy atypical rule: historical comprehensive policies truncate cents before calculating.
        var baseAmount = isHistoricalComprehensive
            ? Math.Truncate(claimed * 100m) / 100m
            : claimed;

        var deductibleRate = ResolveDeductibleRate(normalizedCoverage);
        var deductible = Math.Max(MinimumDeductible, baseAmount * deductibleRate);

        // Legacy atypical rule: the deductible is halved only when the claimed amount is below the threshold.
        if (isHistoricalComprehensive && claimed < HistoricalReductionThreshold)
            deductible *= HistoricalDeductibleFactor;

        if (isPreferredCustomer)
            deductible = Math.Max(PreferredCustomerMinimumDeductible, deductible * PreferredCustomerDeductibleFactor);

        // The net indemnity is computed from the unrounded deductible, as in the legacy code.
        var netIndemnity = Math.Max(0m, baseAmount - deductible);
        netIndemnity = Math.Round(netIndemnity, CurrencyDecimals, MidpointRounding.AwayFromZero);
        deductible = Math.Round(deductible, CurrencyDecimals, MidpointRounding.AwayFromZero);

        var calculationDetail = string.Create(
            CultureInfo.InvariantCulture,
            $"Policy={normalizedPolicyNumber}|Coverage={normalizedCoverage}|Base={baseAmount:F2}|Deductible={deductible:F2}|Net={netIndemnity:F2}");

        return new ClaimSettlement(
            normalizedPolicyNumber,
            normalizedCoverage,
            baseAmount,
            deductible,
            netIndemnity,
            calculationDetail);
    }

    private static decimal ResolveDeductibleRate(string coverage)
    {
        if (coverage.Equals(ComprehensiveCoverage, StringComparison.OrdinalIgnoreCase))
            return ComprehensiveDeductibleRate;
        if (coverage.Equals(LimitedCoverage, StringComparison.OrdinalIgnoreCase))
            return LimitedDeductibleRate;
        return DefaultDeductibleRate;
    }
}
