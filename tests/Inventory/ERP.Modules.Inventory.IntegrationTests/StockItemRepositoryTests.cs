using ERP.Modules.Inventory.Domain.Stock;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.IntegrationTests;

public class StockItemRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static StockItem CreateReceived(Guid companyId, Guid productId, Guid warehouseId, decimal quantity = 100m) =>
        StockItem.Receive(
            Guid.NewGuid(), companyId, productId, warehouseId, "LOT-1", "BATCH-1", null,
            DateOnly.FromDateTime(DateTime.UtcNow), quantity, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_OnHandAndReservedQuantities()
    {
        var repository = new StockItemRepository(_factory.Context);
        var stockItem = CreateReceived(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        stockItem.Reserve(30m, ActorId);

        repository.Add(stockItem);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(stockItem.Id);

        reloaded.Should().NotBeNull();
        reloaded!.OnHandQuantity.Should().Be(100m);
        reloaded.ReservedQuantity.Should().Be(30m);
        reloaded.AvailableQuantity.Should().Be(70m);
    }

    [Fact]
    public async Task GetAvailableAsync_Should_ExcludeLots_WithNoAvailableQuantity()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var repository = new StockItemRepository(_factory.Context);

        var fullyReserved = CreateReceived(companyId, productId, warehouseId, 20m);
        fullyReserved.Reserve(20m, ActorId);
        var partiallyAvailable = CreateReceived(companyId, productId, warehouseId, 20m);
        partiallyAvailable.Reserve(5m, ActorId);

        repository.Add(fullyReserved);
        repository.Add(partiallyAvailable);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var available = await repository.GetAvailableAsync(companyId, productId, warehouseId);

        available.Should().ContainSingle(s => s.Id == partiallyAvailable.Id);
    }

    /// <summary>
    /// Proves the optimistic-concurrency mechanism ("RowVersion-based... prevents overselling") itself
    /// works: EF Core includes the concurrency token's *original* value in the UPDATE's WHERE clause and
    /// throws DbUpdateConcurrencyException when zero rows match. SQL Server's `rowversion` column type
    /// auto-regenerates that value on every row change so a genuinely concurrent writer naturally
    /// triggers this; SQLite (used here) has no such auto-generation, so the loaded entry's tracked
    /// original value is overwritten directly (the standard technique for exercising this path
    /// deterministically) to simulate what a concurrent transaction's auto-generated RowVersion would
    /// have produced - this test verifies EF's conflict *detection*, not SQL Server's auto-generation
    /// (which this SQLite-backed suite cannot exercise).
    /// </summary>
    [Fact]
    public async Task Reserve_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var stockItem = CreateReceived(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m);
        new StockItemRepository(_factory.Context).Add(stockItem);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new StockItemRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(stockItem.Id);
        tracked.Should().NotBeNull();

        tracked!.Reserve(40m, ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(StockItem.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
