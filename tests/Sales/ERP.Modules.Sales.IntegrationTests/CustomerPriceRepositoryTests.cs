using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CustomerPriceAggregate = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;

namespace ERP.Modules.Sales.IntegrationTests;

public class CustomerPriceRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CustomerPriceAggregate CreateFixedPrice(Guid customerId, Guid productId, decimal unitPrice = 90m) =>
        CustomerPriceAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), customerId, productId, Guid.NewGuid(), CustomerPricingType.FixedPrice, unitPrice, null,
            0, new DateOnly(2026, 1, 1), null, priority: 5, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new CustomerPriceRepository(_factory.Context);
        var customerPrice = CreateFixedPrice(Guid.NewGuid(), Guid.NewGuid());

        repository.Add(customerPrice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(customerPrice.Id);

        reloaded.Should().NotBeNull();
        reloaded!.UnitPrice.Should().Be(90m);
        reloaded.PricingType.Should().Be(CustomerPricingType.FixedPrice);
        reloaded.DiscountPercentage.Should().BeNull();
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripDiscountPercentage()
    {
        var repository = new CustomerPriceRepository(_factory.Context);
        var customerPrice = CustomerPriceAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CustomerPricingType.DiscountPercentage, null, 17.5m,
            0, new DateOnly(2026, 1, 1), null, priority: 3, ActorId);

        repository.Add(customerPrice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(customerPrice.Id);

        reloaded!.DiscountPercentage!.Value.Should().Be(17.5m);
        reloaded.UnitPrice.Should().BeNull();
    }

    [Fact]
    public async Task GetByCustomerAndProductAsync_Should_ReturnOnlyMatchingCandidates()
    {
        var repository = new CustomerPriceRepository(_factory.Context);
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var matching = CreateFixedPrice(customerId, productId, 80m);
        var otherProduct = CreateFixedPrice(customerId, Guid.NewGuid(), 81m);
        var otherCustomer = CreateFixedPrice(Guid.NewGuid(), productId, 82m);
        repository.Add(matching);
        repository.Add(otherProduct);
        repository.Add(otherCustomer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetByCustomerAndProductAsync(customerId, productId);

        results.Should().ContainSingle(c => c.Id == matching.Id);
    }

    /// <summary>Concurrency Test - same technique InvoiceRequestRepositoryTests uses: overwrite the
    /// tracked entry's original RowVersion so EF Core's optimistic-concurrency UPDATE WHERE clause
    /// matches zero rows, proving two operators cannot silently clobber each other's edits.</summary>
    [Fact]
    public async Task Update_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new CustomerPriceRepository(_factory.Context);
        var customerPrice = CreateFixedPrice(Guid.NewGuid(), Guid.NewGuid());
        repository.Add(customerPrice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(customerPrice.Id);
        tracked!.Activate(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(CustomerPriceAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
