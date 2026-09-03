using ERP.Modules.Finance.Domain.TaxPosting;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.TaxPosting;

public class TaxPostingCalculationServiceTests
{
    [Theory]
    [InlineData(720, 10, 72)]
    [InlineData(1000, 5, 50)]
    [InlineData(100, 8.5, 8.5)]
    public void ComputeTaxAmount_Should_ComputePercentageOfTaxableAmount(decimal taxableAmount, decimal rate, decimal expected)
    {
        TaxPostingCalculationService.ComputeTaxAmount(taxableAmount, rate).Should().Be(expected);
    }

    [Fact]
    public void IsExempt_Should_BeTrue_When_TaxProfileIdNull()
    {
        TaxPostingCalculationService.IsExempt(null, 1000m, 10m).Should().BeTrue();
    }

    [Fact]
    public void IsExempt_Should_BeTrue_When_TaxableAmountZeroOrNegative()
    {
        TaxPostingCalculationService.IsExempt(Guid.NewGuid(), 0m, 10m).Should().BeTrue();
        TaxPostingCalculationService.IsExempt(Guid.NewGuid(), -5m, 10m).Should().BeTrue();
    }

    [Fact]
    public void IsExempt_Should_BeTrue_When_RateZero()
    {
        TaxPostingCalculationService.IsExempt(Guid.NewGuid(), 1000m, 0m).Should().BeTrue();
    }

    [Fact]
    public void IsExempt_Should_BeFalse_When_ProfileAndPositiveAmountAndRate()
    {
        TaxPostingCalculationService.IsExempt(Guid.NewGuid(), 1000m, 10m).Should().BeFalse();
    }

    [Fact]
    public void BuildPostingDirection_Should_ReturnNoPosting_When_AmountZero()
    {
        var direction = TaxPostingCalculationService.BuildPostingDirection(TaxDirection.Input, 0m);

        direction.PostsAnything.Should().BeFalse();
    }

    [Fact]
    public void BuildPostingDirection_Input_Should_DebitTaxAccount_And_CreditContra()
    {
        var direction = TaxPostingCalculationService.BuildPostingDirection(TaxDirection.Input, 72m);

        direction.TaxAccountDebit.Should().Be(72m);
        direction.TaxAccountCredit.Should().Be(0m);
        direction.ContraDebit.Should().Be(0m);
        direction.ContraCredit.Should().Be(72m);
        direction.PostsAnything.Should().BeTrue();
    }

    [Fact]
    public void BuildPostingDirection_Output_Should_CreditTaxAccount_And_DebitContra()
    {
        var direction = TaxPostingCalculationService.BuildPostingDirection(TaxDirection.Output, 50m);

        direction.TaxAccountDebit.Should().Be(0m);
        direction.TaxAccountCredit.Should().Be(50m);
        direction.ContraDebit.Should().Be(50m);
        direction.ContraCredit.Should().Be(0m);
    }

    [Fact]
    public void BuildPostingDirection_Should_AlwaysBalance()
    {
        var input = TaxPostingCalculationService.BuildPostingDirection(TaxDirection.Input, 123.45m);
        var output = TaxPostingCalculationService.BuildPostingDirection(TaxDirection.Output, 123.45m);

        (input.TaxAccountDebit + input.ContraDebit).Should().Be(input.TaxAccountCredit + input.ContraCredit);
        (output.TaxAccountDebit + output.ContraDebit).Should().Be(output.TaxAccountCredit + output.ContraCredit);
    }
}
