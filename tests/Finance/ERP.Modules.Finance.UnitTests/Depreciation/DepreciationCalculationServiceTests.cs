using ERP.Modules.Finance.Domain.Depreciation;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Depreciation;

/// <summary>
/// DepreciationCalculationService is a pure, stateless, static class with zero repository/EF/MediatR
/// dependency (docs/specifications/usecases/finance/DepreciationManagement.md, Calculation Engine) - every
/// test here calls the static methods directly with primitive inputs, no test infrastructure of any kind.
/// </summary>
public class DepreciationCalculationServiceTests
{
    // ---------- MonthsPerPeriod ----------

    [Theory]
    [InlineData(DepreciationFrequency.Monthly, 1)]
    [InlineData(DepreciationFrequency.Quarterly, 3)]
    [InlineData(DepreciationFrequency.Annually, 12)]
    public void MonthsPerPeriod_Should_MapFrequencyToMonths(DepreciationFrequency frequency, int expected)
    {
        DepreciationCalculationService.MonthsPerPeriod(frequency).Should().Be(expected);
    }

    [Fact]
    public void MonthsPerPeriod_Should_Throw_When_FrequencyUnsupported()
    {
        var act = () => DepreciationCalculationService.MonthsPerPeriod((DepreciationFrequency)999);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ---------- TotalPeriods ----------

    [Theory]
    [InlineData(36, DepreciationFrequency.Monthly, 36)]
    [InlineData(36, DepreciationFrequency.Quarterly, 12)]
    [InlineData(12, DepreciationFrequency.Annually, 1)]
    [InlineData(1, DepreciationFrequency.Monthly, 1)]
    [InlineData(120, DepreciationFrequency.Monthly, 120)]
    public void TotalPeriods_Should_ComputeExactDivisions(int usefulLifeMonths, DepreciationFrequency frequency, int expected)
    {
        DepreciationCalculationService.TotalPeriods(usefulLifeMonths, frequency).Should().Be(expected);
    }

    [Fact]
    public void TotalPeriods_Should_RoundUp_ForPartialTrailingPeriod()
    {
        // 10 months at Quarterly (3 months/period) = 3.33... periods, rounded up so a partial trailing period
        // is still generated (Calculation Engine: "its own amount is capped/plugged by the caller's own
        // generation loop").
        DepreciationCalculationService.TotalPeriods(10, DepreciationFrequency.Quarterly).Should().Be(4);
    }

    // ---------- Round ----------

    [Theory]
    [InlineData(10.005, 10.01)]
    [InlineData(10.004, 10.00)]
    [InlineData(10.015, 10.02)]
    [InlineData(-10.005, -10.01)]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    public void Round_Should_UseMidpointRoundingAwayFromZero_ToTwoDecimalPlaces(decimal amount, decimal expected)
    {
        DepreciationCalculationService.Round(amount).Should().Be(expected);
    }

    // ---------- StraightLineAmount ----------

    [Fact]
    public void StraightLineAmount_Should_DivideDepreciableAmountEvenly()
    {
        var amount = DepreciationCalculationService.StraightLineAmount(depreciableBase: 10_000m, residualValue: 1_000m, totalPeriods: 36);

        // (10000 - 1000) / 36 = 250.00
        amount.Should().Be(250.00m);
    }

    [Fact]
    public void StraightLineAmount_Should_RespectResidualValue()
    {
        var amount = DepreciationCalculationService.StraightLineAmount(depreciableBase: 10_000m, residualValue: 0m, totalPeriods: 10);

        amount.Should().Be(1_000m);
    }

    [Fact]
    public void StraightLineAmount_Should_HandleOneMonthUsefulLife()
    {
        var totalPeriods = DepreciationCalculationService.TotalPeriods(1, DepreciationFrequency.Monthly);

        var amount = DepreciationCalculationService.StraightLineAmount(12_000m, 0m, totalPeriods);

        totalPeriods.Should().Be(1);
        amount.Should().Be(12_000m);
    }

    [Fact]
    public void StraightLineAmount_Should_HandleVeryLongUsefulLife()
    {
        var totalPeriods = DepreciationCalculationService.TotalPeriods(usefulLifeMonths: 480, DepreciationFrequency.Monthly); // 40 years

        var amount = DepreciationCalculationService.StraightLineAmount(48_000m, 0m, totalPeriods);

        totalPeriods.Should().Be(480);
        amount.Should().Be(100.00m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StraightLineAmount_Should_ReturnZero_When_TotalPeriodsNotPositive(int totalPeriods)
    {
        DepreciationCalculationService.StraightLineAmount(10_000m, 0m, totalPeriods).Should().Be(0m);
    }

    [Fact]
    public void StraightLineAmount_Should_SumExactlyToDepreciableAmount_AcrossAllPeriods_WithFinalPeriodAbsorbingRemainder()
    {
        const int totalPeriods = 7; // does not divide evenly - proves rounding remainder is absorbable
        const decimal depreciableBase = 10_000m;
        const decimal residualValue = 0m;
        var totalDepreciable = depreciableBase - residualValue;

        var perPeriod = DepreciationCalculationService.StraightLineAmount(depreciableBase, residualValue, totalPeriods);
        var accumulated = 0m;
        for (var i = 0; i < totalPeriods; i++)
        {
            var isLast = i == totalPeriods - 1;
            var amount = isLast ? DepreciationCalculationService.Round(totalDepreciable - accumulated) : perPeriod;
            accumulated += amount;
        }

        accumulated.Should().Be(totalDepreciable);
    }

    // ---------- DoubleDecliningRate ----------

    [Fact]
    public void DoubleDecliningRate_Should_Be_TwoOverUsefulLifeYears()
    {
        // 60 months = 5 years -> 2 / 5 = 0.4
        DepreciationCalculationService.DoubleDecliningRate(60).Should().Be(0.4m);
    }

    [Fact]
    public void DoubleDecliningRate_Should_Be_TwoOverOneYear_ForTwelveMonths()
    {
        DepreciationCalculationService.DoubleDecliningRate(12).Should().Be(2m);
    }

    [Fact]
    public void DoubleDecliningRate_Should_ReturnZero_When_UsefulLifeMonthsNotPositive()
    {
        DepreciationCalculationService.DoubleDecliningRate(0).Should().Be(0m);
    }

    // ---------- DecliningBalanceAmount ----------

    [Fact]
    public void DecliningBalanceAmount_Should_ApplyAnnualRate_ProratedByFrequency_Annually()
    {
        // periodRate = 0.2 / 12 * 12 = 0.2 (Annually = 12 months/period)
        var amount = DepreciationCalculationService.DecliningBalanceAmount(
            netBookValueAtPeriodStart: 10_000m, annualDepreciationRate: 0.2m, DepreciationFrequency.Annually, remainingDepreciableAmount: 100_000m);

        amount.Should().Be(2_000m);
    }

    [Fact]
    public void DecliningBalanceAmount_Should_ApplyAnnualRate_ProratedByFrequency_Monthly()
    {
        // periodRate = 0.24 / 12 * 1 = 0.02
        var amount = DepreciationCalculationService.DecliningBalanceAmount(
            netBookValueAtPeriodStart: 10_000m, annualDepreciationRate: 0.24m, DepreciationFrequency.Monthly, remainingDepreciableAmount: 100_000m);

        amount.Should().Be(200.00m);
    }

    [Fact]
    public void DecliningBalanceAmount_Should_CapAtRemainingDepreciableAmount_ForFinalPeriodPlug()
    {
        // Raw formula result (1000 * 1.0 = 1000) exceeds the remaining depreciable amount (500) - the terminal-
        // period plug (Calculation Engine, Risk) caps it so AccumulatedDepreciation never exceeds
        // DepreciableBase - ResidualValue.
        var amount = DepreciationCalculationService.DecliningBalanceAmount(
            netBookValueAtPeriodStart: 1_000m, annualDepreciationRate: 1.0m, DepreciationFrequency.Annually, remainingDepreciableAmount: 500m);

        amount.Should().Be(500m);
    }

    [Fact]
    public void DecliningBalanceAmount_Should_NeverBeNegative_When_RemainingDepreciableAmountIsNegative()
    {
        var amount = DepreciationCalculationService.DecliningBalanceAmount(
            netBookValueAtPeriodStart: 1_000m, annualDepreciationRate: 0.5m, DepreciationFrequency.Annually, remainingDepreciableAmount: -100m);

        amount.Should().Be(0m);
    }

    // ---------- Double Declining Balance (via DecliningBalanceAmount + DoubleDecliningRate) ----------

    [Fact]
    public void DoubleDecliningBalance_Should_Match_HandComputedExample_FirstPeriod()
    {
        // 5-year useful life (60 months), DepreciableBase 10,000, no residual, Annually. DDB rate = 2/5 = 0.4.
        // Period 1: NBV = 10,000 -> amount = 10,000 * 0.4 = 4,000.
        var rate = DepreciationCalculationService.DoubleDecliningRate(60);
        var amount = DepreciationCalculationService.DecliningBalanceAmount(10_000m, rate, DepreciationFrequency.Annually, 10_000m);

        rate.Should().Be(0.4m);
        amount.Should().Be(4_000m);
    }

    [Fact]
    public void DoubleDecliningBalance_Should_Match_HandComputedExample_SecondPeriod()
    {
        // Period 2: NBV = 10,000 - 4,000 = 6,000 -> amount = 6,000 * 0.4 = 2,400.
        var rate = DepreciationCalculationService.DoubleDecliningRate(60);
        var amount = DepreciationCalculationService.DecliningBalanceAmount(6_000m, rate, DepreciationFrequency.Annually, 6_000m);

        amount.Should().Be(2_400m);
    }

    [Fact]
    public void DoubleDecliningBalance_Should_UseDoubleTheStraightLineRate_Compared_To_DecliningBalance()
    {
        // A 10-year (120-month) useful life: straight-line rate would be 1/10 = 0.10/yr; DDB fixes the rate at
        // 2/10 = 0.20/yr - double the straight-line rate, per the method's own name and definition.
        var ddbRate = DepreciationCalculationService.DoubleDecliningRate(120);

        ddbRate.Should().Be(0.20m);
        ddbRate.Should().Be(2m * (1m / 10m));
    }

    // ---------- UnitsOfProductionAmount ----------

    [Fact]
    public void UnitsOfProductionAmount_Should_BeProportionalToActualOverTotalUnits()
    {
        // (10000 - 1000) * (250 / 1000) = 9000 * 0.25 = 2250
        var amount = DepreciationCalculationService.UnitsOfProductionAmount(
            depreciableBase: 10_000m, residualValue: 1_000m, actualUnitsProduced: 250m, totalProductionUnits: 1_000m, remainingDepreciableAmount: 9_000m);

        amount.Should().Be(2_250m);
    }

    [Fact]
    public void UnitsOfProductionAmount_Should_ReturnZero_When_ActualUnitsIsZero()
    {
        var amount = DepreciationCalculationService.UnitsOfProductionAmount(
            depreciableBase: 10_000m, residualValue: 0m, actualUnitsProduced: 0m, totalProductionUnits: 1_000m, remainingDepreciableAmount: 10_000m);

        amount.Should().Be(0m);
    }

    [Fact]
    public void UnitsOfProductionAmount_Should_ReturnZero_When_TotalProductionUnitsNotPositive()
    {
        var amount = DepreciationCalculationService.UnitsOfProductionAmount(
            depreciableBase: 10_000m, residualValue: 0m, actualUnitsProduced: 100m, totalProductionUnits: 0m, remainingDepreciableAmount: 10_000m);

        amount.Should().Be(0m);
    }

    [Fact]
    public void UnitsOfProductionAmount_Should_CapAtRemainingDepreciableAmount()
    {
        // Actual units producing more than the depreciable base allows - capped so AccumulatedDepreciation
        // never exceeds DepreciableBase - ResidualValue.
        var amount = DepreciationCalculationService.UnitsOfProductionAmount(
            depreciableBase: 10_000m, residualValue: 0m, actualUnitsProduced: 900m, totalProductionUnits: 1_000m, remainingDepreciableAmount: 500m);

        amount.Should().Be(500m);
    }

    [Fact]
    public void UnitsOfProductionAmount_Should_RespectResidualValue_InTheNumeratorBase()
    {
        var withoutResidual = DepreciationCalculationService.UnitsOfProductionAmount(10_000m, 0m, 100m, 1_000m, 10_000m);
        var withResidual = DepreciationCalculationService.UnitsOfProductionAmount(10_000m, 2_000m, 100m, 1_000m, 8_000m);

        withoutResidual.Should().Be(1_000m); // 10000 * 0.10
        withResidual.Should().Be(800m); // (10000 - 2000) * 0.10
    }

    // ---------- Determinism (Business Rule 1) ----------

    [Fact]
    public void Calculations_Should_BeDeterministic_ForIdenticalInputs()
    {
        var first = DepreciationCalculationService.DecliningBalanceAmount(10_000m, 0.2m, DepreciationFrequency.Monthly, 9_500m);
        var second = DepreciationCalculationService.DecliningBalanceAmount(10_000m, 0.2m, DepreciationFrequency.Monthly, 9_500m);
        var third = DepreciationCalculationService.UnitsOfProductionAmount(10_000m, 1_000m, 300m, 900m, 8_500m);
        var fourth = DepreciationCalculationService.UnitsOfProductionAmount(10_000m, 1_000m, 300m, 900m, 8_500m);

        first.Should().Be(second);
        third.Should().Be(fourth);
    }
}
