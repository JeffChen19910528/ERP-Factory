using ERP.Modules.Currency.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using CurrencyAggregate = global::ERP.Modules.Currency.Domain.Currencies.Currency;

namespace ERP.Modules.Currency.IntegrationTests;

public class CurrencyRepositoryTests : IDisposable
{
    private readonly CurrencyDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithExchangeRates()
    {
        var repository = new CurrencyRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var currency = CurrencyAggregate.Create(tenantId, "usd", "US Dollar", "$", 2, ActorId);
        currency.AddExchangeRate(new DateOnly(2026, 1, 1), 31.5m, ActorId);

        repository.Add(currency);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(currency.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("USD");
        reloaded.ExchangeRates.Should().ContainSingle(r => r.Rate == 31.5m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToTenant()
    {
        var repository = new CurrencyRepository(_factory.Context);
        var tenantId1 = Guid.NewGuid();
        var tenantId2 = Guid.NewGuid();

        var currency = CurrencyAggregate.Create(tenantId1, "usd", "US Dollar", "$", 2, ActorId);
        repository.Add(currency);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenantId1, "USD")).Should().BeTrue();
        (await repository.CodeExistsAsync(tenantId2, "USD")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedCurrency_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new CurrencyRepository(_factory.Context);
        var currency = CurrencyAggregate.Create(Guid.NewGuid(), "usd", "US Dollar", "$", 2, ActorId);
        repository.Add(currency);
        await _factory.Context.SaveChangesAsync();

        currency.Activate(ActorId);
        currency.Deactivate(ActorId);
        currency.Archive(ActorId);
        repository.Update(currency);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(currency.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
