using Mundialito.Domain.Claims;

namespace Mundialito.UnitTests.Domain;

public class ClaimSettlementTests
{
    [Fact]
    public void Standard_claim_applies_the_coverage_rate()
    {
        var settlement = ClaimSettlement.Create("POL-001", "Limitada", 10000.00m, false);

        Assert.Equal("POL-001", settlement.PolicyNumber);
        Assert.Equal("Limitada", settlement.Coverage);
        Assert.Equal(10000.00m, settlement.BaseAmount);
        Assert.Equal(1500.00m, settlement.Deductible);
        Assert.Equal(8500.00m, settlement.NetIndemnity);
        Assert.Equal("Policy=POL-001|Coverage=Limitada|Base=10000.00|Deductible=1500.00|Net=8500.00", settlement.CalculationDetail);
    }

    [Fact]
    public void Missing_policy_and_coverage_use_defaults_and_the_minimum_deductible()
    {
        var settlement = ClaimSettlement.Create(null, null, 1000.00m, false);

        Assert.Equal(string.Empty, settlement.PolicyNumber);
        Assert.Equal("Terceros", settlement.Coverage);
        Assert.Equal(250.00m, settlement.Deductible);
        Assert.Equal(750.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Policy_number_is_trimmed_and_uppercased_and_coverage_is_trimmed()
    {
        var settlement = ClaimSettlement.Create("  pol-002  ", "  Amplia ", 5000.00m, false);

        Assert.Equal("POL-002", settlement.PolicyNumber);
        Assert.Equal("Amplia", settlement.Coverage);
        Assert.Equal(500.00m, settlement.Deductible);
        Assert.Equal(4500.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Negative_claimed_amount_is_clamped_to_zero()
    {
        var settlement = ClaimSettlement.Create("POL-003", "Terceros", -500.00m, false);

        Assert.Equal(0m, settlement.BaseAmount);
        Assert.Equal(250.00m, settlement.Deductible);
        Assert.Equal(0m, settlement.NetIndemnity);
    }

    [Fact]
    public void Historical_comprehensive_policy_below_threshold_truncates_cents_and_halves_the_deductible()
    {
        var settlement = ClaimSettlement.Create("POL-HIST-001", "Amplia", 2000.999m, false);

        Assert.Equal(2000.99m, settlement.BaseAmount);
        Assert.Equal(125.00m, settlement.Deductible);
        Assert.Equal(1875.99m, settlement.NetIndemnity);
        Assert.Equal("Policy=POL-HIST-001|Coverage=Amplia|Base=2000.99|Deductible=125.00|Net=1875.99", settlement.CalculationDetail);
    }

    [Fact]
    public void Historical_rule_is_case_insensitive_for_policy_and_coverage()
    {
        var settlement = ClaimSettlement.Create("pol-hist-002", "AMPLIA", 2400.00m, false);

        Assert.Equal("POL-HIST-002", settlement.PolicyNumber);
        Assert.Equal(125.00m, settlement.Deductible);
        Assert.Equal(2275.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Historical_policy_with_other_coverage_keeps_the_regular_calculation()
    {
        var settlement = ClaimSettlement.Create("POL-HIST-003", "Limitada", 2000.999m, false);

        Assert.Equal(2000.999m, settlement.BaseAmount);
        Assert.Equal(300.15m, settlement.Deductible);
        Assert.Equal(1700.85m, settlement.NetIndemnity);
        Assert.Equal("Policy=POL-HIST-003|Coverage=Limitada|Base=2001.00|Deductible=300.15|Net=1700.85", settlement.CalculationDetail);
    }

    [Fact]
    public void Non_historical_comprehensive_policy_never_gets_the_atypical_rule()
    {
        var settlement = ClaimSettlement.Create("POL-100", "Amplia", 2000.999m, false);

        Assert.Equal(2000.999m, settlement.BaseAmount);
        Assert.Equal(250.00m, settlement.Deductible);
        Assert.Equal(1751.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Boundary_exactly_at_2500_does_not_halve_the_deductible()
    {
        var settlement = ClaimSettlement.Create("POL-HIST-004", "Amplia", 2500.00m, false);

        Assert.Equal(2500.00m, settlement.BaseAmount);
        Assert.Equal(250.00m, settlement.Deductible);
        Assert.Equal(2250.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Boundary_just_below_2500_halves_the_deductible()
    {
        var settlement = ClaimSettlement.Create("POL-HIST-005", "Amplia", 2499.99m, false);

        Assert.Equal(2499.99m, settlement.BaseAmount);
        Assert.Equal(125.00m, settlement.Deductible);
        Assert.Equal(2374.99m, settlement.NetIndemnity);
    }

    [Fact]
    public void Preferred_customer_reduces_the_deductible_by_ten_percent()
    {
        var settlement = ClaimSettlement.Create("POL-004", "Limitada", 10000.00m, true);

        Assert.Equal(1350.00m, settlement.Deductible);
        Assert.Equal(8650.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Preferred_customer_deductible_never_falls_below_the_floor()
    {
        // The smallest deductible reachable is 250 * 0.5 (historical rule) * 0.9 = 112.50,
        // so the 100.00 floor acts as a safety net and must never be undercut.
        var settlement = ClaimSettlement.Create("POL-HIST-006", "Amplia", 0m, true);

        Assert.Equal(112.50m, settlement.Deductible);
        Assert.True(settlement.Deductible >= 100.00m);
        Assert.Equal(0m, settlement.NetIndemnity);
    }

    [Fact]
    public void Preferred_customer_with_minimum_deductible_pays_225()
    {
        var settlement = ClaimSettlement.Create("POL-005", "Terceros", 1000.00m, true);

        Assert.Equal(225.00m, settlement.Deductible);
        Assert.Equal(775.00m, settlement.NetIndemnity);
    }

    [Fact]
    public void Amounts_are_rounded_to_two_decimals_away_from_zero()
    {
        // Deductible = 12500.25 * 0.10 = 1250.025 -> 1250.03 (banker's rounding would give 1250.02).
        // Net = 12500.25 - 1250.025 = 11250.225 -> 11250.23 (banker's rounding would give 11250.22).
        var settlement = ClaimSettlement.Create("POL-006", "Amplia", 12500.25m, false);

        Assert.Equal(1250.03m, settlement.Deductible);
        Assert.Equal(11250.23m, settlement.NetIndemnity);
        Assert.Equal("Policy=POL-006|Coverage=Amplia|Base=12500.25|Deductible=1250.03|Net=11250.23", settlement.CalculationDetail);
    }
}
