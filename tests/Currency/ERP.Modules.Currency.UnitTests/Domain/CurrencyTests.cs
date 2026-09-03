using ERP.Modules.Currency.Domain.Currencies;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using CurrencyAggregate = global::ERP.Modules.Currency.Domain.Currencies.Currency;

namespace ERP.Modules.Currency.UnitTests.Domain;

public class CurrencyTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CurrencyAggregate CreateCurrency() =>
        CurrencyAggregate.Create(TenantId, "usd", "US Dollar", "$", 2, ActorId);

    [Fact]
    public void Create_Should_CreateDraftCurrency()
    {
        var currency = CreateCurrency();

        currency.Code.Should().Be("USD");
        currency.Status.Should().Be(CurrencyStatus.Draft);
        currency.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CurrencyCreated");
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    public void Create_Should_Throw_When_CodeNotThreeLetters(string code)
    {
        var act = () => CurrencyAggregate.Create(TenantId, code, "US Dollar", "$", 2, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CURRENCY_CODE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_DecimalPlacesOutOfRange()
    {
        var act = () => CurrencyAggregate.Create(TenantId, "usd", "US Dollar", "$", 7, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CURRENCY_DECIMAL_PLACES_INVALID");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var currency = CreateCurrency();

        currency.Activate(ActorId);
        currency.Status.Should().Be(CurrencyStatus.Active);
        currency.IsUsable().Should().BeTrue();

        currency.Deactivate(ActorId);
        currency.Status.Should().Be(CurrencyStatus.Inactive);

        currency.Archive(ActorId);
        currency.Status.Should().Be(CurrencyStatus.Archived);
        currency.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void AddExchangeRate_Should_Throw_When_RateNotPositive()
    {
        var currency = CreateCurrency();

        var act = () => currency.AddExchangeRate(new DateOnly(2026, 1, 1), 0, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CURRENCY_EXCHANGE_RATE_INVALID");
    }

    [Fact]
    public void AddExchangeRate_Should_Throw_When_DateAlreadyHasRate()
    {
        var currency = CreateCurrency();
        var date = new DateOnly(2026, 1, 1);
        currency.AddExchangeRate(date, 31.5m, ActorId);

        var act = () => currency.AddExchangeRate(date, 32.0m, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CURRENCY_EXCHANGE_RATE_IMMUTABLE");
    }

    [Fact]
    public void GetRateAsOf_Should_ReturnMostRecentRate_OnOrBeforeDate()
    {
        var currency = CreateCurrency();
        currency.AddExchangeRate(new DateOnly(2026, 1, 1), 31.0m, ActorId);
        currency.AddExchangeRate(new DateOnly(2026, 2, 1), 31.5m, ActorId);

        var rate = currency.GetRateAsOf(new DateOnly(2026, 1, 15));

        rate.Should().NotBeNull();
        rate!.Rate.Should().Be(31.0m);
    }

    [Fact]
    public void GetRateAsOf_Should_ReturnNull_When_NoRateExistsBeforeDate()
    {
        var currency = CreateCurrency();
        currency.AddExchangeRate(new DateOnly(2026, 2, 1), 31.5m, ActorId);

        var rate = currency.GetRateAsOf(new DateOnly(2026, 1, 15));

        rate.Should().BeNull();
    }
}
