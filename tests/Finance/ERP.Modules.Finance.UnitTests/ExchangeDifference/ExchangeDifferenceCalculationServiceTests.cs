using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.ExchangeDifference;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.ExchangeDifference;

/// <summary>
/// ExchangeDifferenceCalculationService is a pure, stateless, static class with zero repository/EF/MediatR
/// dependency (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Calculation Engine,
/// Acceptance Criterion 1) - every test here calls the static methods directly with primitive inputs.
/// </summary>
public class ExchangeDifferenceCalculationServiceTests
{
    // ---------- Round ----------

    [Theory]
    [InlineData(10.005, 10.01)]
    [InlineData(10.004, 10.00)]
    [InlineData(-10.005, -10.01)]
    [InlineData(0, 0)]
    public void Round_Should_UseMidpointRoundingAwayFromZero_ToTwoDecimalPlaces(decimal amount, decimal expected)
    {
        ExchangeDifferenceCalculationService.Round(amount).Should().Be(expected);
    }

    // ---------- EnsureRateIsValid / ConvertToFunctional ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void EnsureRateIsValid_Should_Throw_When_RateNotPositive(decimal rate)
    {
        var act = () => ExchangeDifferenceCalculationService.EnsureRateIsValid(rate);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EXCHANGE_RATE_INVALID");
    }

    [Fact]
    public void ConvertToFunctional_Should_MultiplyAndRound()
    {
        ExchangeDifferenceCalculationService.ConvertToFunctional(1000m, 1.2345m).Should().Be(1234.50m);
    }

    [Fact]
    public void ConvertToFunctional_Should_CarryTheSignOfTheForeignAmountThrough()
    {
        ExchangeDifferenceCalculationService.ConvertToFunctional(-500m, 2m).Should().Be(-1000m);
    }

    [Fact]
    public void ConvertToFunctional_Should_Throw_When_RateNotPositive()
    {
        var act = () => ExchangeDifferenceCalculationService.ConvertToFunctional(100m, 0m);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EXCHANGE_RATE_INVALID");
    }

    // ---------- ExchangeDifference ----------

    [Fact]
    public void ExchangeDifference_Should_Be_RevaluedMinusCarrying()
    {
        // 1000 FC at 1.10 (carrying) vs 1.20 (revaluation): 1200 - 1100 = 100
        var difference = ExchangeDifferenceCalculationService.ExchangeDifference(1000m, 1.10m, 1.20m);

        difference.Should().Be(100m);
    }

    [Fact]
    public void ExchangeDifference_Should_BeZero_When_RateUnchanged()
    {
        ExchangeDifferenceCalculationService.ExchangeDifference(1000m, 1.5m, 1.5m).Should().Be(0m);
    }

    [Fact]
    public void ExchangeDifference_Should_BeNegative_When_RateFalls()
    {
        ExchangeDifferenceCalculationService.ExchangeDifference(1000m, 1.20m, 1.10m).Should().Be(-100m);
    }

    // ---------- IsDebitNatural / ClassifyOutcome - all five AccountGroup values ----------

    [Theory]
    [InlineData(AccountGroup.Asset, true)]
    [InlineData(AccountGroup.Expense, true)]
    [InlineData(AccountGroup.Liability, false)]
    [InlineData(AccountGroup.Equity, false)]
    [InlineData(AccountGroup.Revenue, false)]
    public void IsDebitNatural_Should_ReflectNormalBalanceSide(AccountGroup accountGroup, bool expected)
    {
        ExchangeDifferenceCalculationService.IsDebitNatural(accountGroup).Should().Be(expected);
    }

    [Theory]
    [InlineData(AccountGroup.Asset, 100, ExchangeDifferenceOutcome.Gain)]
    [InlineData(AccountGroup.Asset, -100, ExchangeDifferenceOutcome.Loss)]
    [InlineData(AccountGroup.Expense, 100, ExchangeDifferenceOutcome.Gain)]
    [InlineData(AccountGroup.Expense, -100, ExchangeDifferenceOutcome.Loss)]
    [InlineData(AccountGroup.Liability, 100, ExchangeDifferenceOutcome.Loss)]
    [InlineData(AccountGroup.Liability, -100, ExchangeDifferenceOutcome.Gain)]
    [InlineData(AccountGroup.Equity, 100, ExchangeDifferenceOutcome.Loss)]
    [InlineData(AccountGroup.Equity, -100, ExchangeDifferenceOutcome.Gain)]
    [InlineData(AccountGroup.Revenue, 100, ExchangeDifferenceOutcome.Loss)]
    [InlineData(AccountGroup.Revenue, -100, ExchangeDifferenceOutcome.Gain)]
    public void ClassifyOutcome_Should_ClassifyCorrectly_ForAllFiveAccountGroups(
        AccountGroup accountGroup, decimal difference, ExchangeDifferenceOutcome expected)
    {
        ExchangeDifferenceCalculationService.ClassifyOutcome(accountGroup, difference).Should().Be(expected);
    }

    [Theory]
    [InlineData(AccountGroup.Asset)]
    [InlineData(AccountGroup.Liability)]
    public void ClassifyOutcome_Should_ReturnNone_When_DifferenceIsZero(AccountGroup accountGroup)
    {
        ExchangeDifferenceCalculationService.ClassifyOutcome(accountGroup, 0m).Should().Be(ExchangeDifferenceOutcome.None);
    }

    // ---------- BuildPostingDirection - always balanced ----------

    [Fact]
    public void BuildPostingDirection_Should_ReturnNoPosting_When_DifferenceIsZero()
    {
        var direction = ExchangeDifferenceCalculationService.BuildPostingDirection(AccountGroup.Asset, 0m);

        direction.PostsAnything.Should().BeFalse();
        direction.AccountDebit.Should().Be(0m);
        direction.AccountCredit.Should().Be(0m);
        direction.ContraDebit.Should().Be(0m);
        direction.ContraCredit.Should().Be(0m);
    }

    [Theory]
    [InlineData(AccountGroup.Asset, 150.25)]
    [InlineData(AccountGroup.Asset, -150.25)]
    [InlineData(AccountGroup.Liability, 150.25)]
    [InlineData(AccountGroup.Liability, -150.25)]
    [InlineData(AccountGroup.Expense, 999.99)]
    [InlineData(AccountGroup.Equity, -1.5)]
    [InlineData(AccountGroup.Revenue, 42)]
    public void BuildPostingDirection_Should_AlwaysBalance(AccountGroup accountGroup, decimal difference)
    {
        var direction = ExchangeDifferenceCalculationService.BuildPostingDirection(accountGroup, difference);

        var totalDebit = direction.AccountDebit + direction.ContraDebit;
        var totalCredit = direction.AccountCredit + direction.ContraCredit;

        totalDebit.Should().Be(totalCredit);
        (direction.AccountDebit > 0 ^ direction.AccountCredit > 0).Should().BeTrue("exactly one side of the Account's own line must be positive");
    }

    [Fact]
    public void BuildPostingDirection_Should_DebitAsset_And_CreditGain_When_AssetGainsValue()
    {
        var direction = ExchangeDifferenceCalculationService.BuildPostingDirection(AccountGroup.Asset, 100m);

        direction.Outcome.Should().Be(ExchangeDifferenceOutcome.Gain);
        direction.AccountDebit.Should().Be(100m);
        direction.ContraCredit.Should().Be(100m);
    }

    [Fact]
    public void BuildPostingDirection_Should_DebitLoss_And_CreditLiability_When_LiabilityGrows()
    {
        var direction = ExchangeDifferenceCalculationService.BuildPostingDirection(AccountGroup.Liability, 100m);

        direction.Outcome.Should().Be(ExchangeDifferenceOutcome.Loss);
        direction.AccountCredit.Should().Be(100m);
        direction.ContraDebit.Should().Be(100m);
    }
}
