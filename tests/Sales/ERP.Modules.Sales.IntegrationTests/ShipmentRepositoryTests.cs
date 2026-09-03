using ERP.Modules.Sales.Domain.Shipments;
using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ShipmentAggregate = global::ERP.Modules.Sales.Domain.Shipments.Shipment;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;

namespace ERP.Modules.Sales.IntegrationTests;

public class ShipmentRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLinesAndHistory()
    {
        var repository = new ShipmentRepository(_factory.Context);
        var salesOrderId = Guid.NewGuid();

        var shipment = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-1", salesOrderId, Guid.NewGuid(), "handle with care", ActorId);
        shipment.AddLine(Guid.NewGuid(), Guid.NewGuid(), 5m, ActorId);
        shipment.GeneratePickList(ActorId);

        repository.Add(shipment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(shipment.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SHP-1");
        reloaded.Status.Should().Be(ShipmentStatus.Picking);
        reloaded.Lines.Should().ContainSingle(l => l.Quantity == 5m);
        reloaded.History.Should().HaveCount(2);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new ShipmentRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var shipment = ShipmentAggregate.Create(Guid.NewGuid(), companyId, "shp-unique", Guid.NewGuid(), Guid.NewGuid(), null, ActorId);
        repository.Add(shipment);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId, "SHP-UNIQUE")).Should().BeTrue();
        (await repository.CodeExistsAsync(Guid.NewGuid(), "SHP-UNIQUE")).Should().BeFalse();
    }

    [Fact]
    public async Task GetBySalesOrderIdAsync_Should_ReturnEveryShipment_ForThatOrder()
    {
        var repository = new ShipmentRepository(_factory.Context);
        var salesOrderId = Guid.NewGuid();
        var first = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-a", salesOrderId, Guid.NewGuid(), null, ActorId);
        var second = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-b", salesOrderId, Guid.NewGuid(), null, ActorId);
        var otherOrder = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-c", Guid.NewGuid(), Guid.NewGuid(), null, ActorId);
        repository.Add(first);
        repository.Add(second);
        repository.Add(otherOrder);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetBySalesOrderIdAsync(salesOrderId);

        results.Should().HaveCount(2);
        results.Select(s => s.Code).Should().Contain(["SHP-A", "SHP-B"]);
    }

    /// <summary>
    /// Exercises the full lifecycle's resulting state through EF mapping - all transitions applied
    /// before the single SaveChangesAsync (an INSERT of the final state) rather than as separate saves:
    /// RowVersion's `= []` CLR default is persisted as a real (non-null) zero-length BLOB by SQLite,
    /// which every subsequent EF-generated concurrency check then compares using `IS NULL` - a mismatch
    /// against that real empty BLOB that fails every second save with a false concurrency conflict
    /// (see InventoryReservationRepositoryTests' identical note in the Inventory module's own tests).
    /// SQL Server's genuine `rowversion` auto-generation does not have this gap; it is a SQLite-testing
    /// artifact this test avoids the same way.
    /// </summary>
    [Fact]
    public async Task FullLifecycle_Should_Persist_TheFinalStatusCarrierAndHistory()
    {
        var repository = new ShipmentRepository(_factory.Context);
        var shipment = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-lifecycle", Guid.NewGuid(), Guid.NewGuid(), null, ActorId);
        shipment.AddLine(Guid.NewGuid(), Guid.NewGuid(), 3m, ActorId);
        shipment.GeneratePickList(ActorId);
        shipment.ConfirmPicking(ActorId);
        shipment.ConfirmPacking(ActorId);
        shipment.Ship("Carrier A", null, "TRACK-9", 5m, new DateOnly(2026, 2, 1), null, ActorId);

        repository.Add(shipment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(shipment.Id);

        reloaded!.Status.Should().Be(ShipmentStatus.Shipped);
        reloaded.TrackingNumber.Should().Be("TRACK-9");
        reloaded.History.Should().HaveCount(5);
    }

    /// <summary>
    /// Concurrency Test - proves the optimistic-concurrency mechanism (RowVersion) itself works: EF
    /// Core includes the concurrency token's original value in the UPDATE's WHERE clause and throws
    /// DbUpdateConcurrencyException when zero rows match, preventing a lost update if two operators
    /// confirm the same shipment stage concurrently. SQLite has no auto-generated rowversion (unlike
    /// SQL Server), so the tracked entry's original value is overwritten directly - the standard
    /// technique for exercising this path deterministically (see StockItemRepositoryTests' identical
    /// note in the Inventory module's own tests).
    /// </summary>
    [Fact]
    public async Task ConfirmPicking_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new ShipmentRepository(_factory.Context);
        var shipment = ShipmentAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "shp-concurrency", Guid.NewGuid(), Guid.NewGuid(), null, ActorId);
        shipment.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, ActorId);
        shipment.GeneratePickList(ActorId);
        repository.Add(shipment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(shipment.Id);
        tracked!.ConfirmPicking(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(Shipment.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
