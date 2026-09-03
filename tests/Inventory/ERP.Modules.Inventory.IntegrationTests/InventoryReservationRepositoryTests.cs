using ERP.Modules.Inventory.Domain.Reservations;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ReservationAggregate = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.IntegrationTests;

public class InventoryReservationRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ReservationAggregate CreateRequested(string sourceEntityId, decimal quantity = 100m) =>
        ReservationAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Sales.SalesOrder", sourceEntityId, Guid.NewGuid(),
            priority: 0, expiresAt: null, [(Guid.NewGuid(), quantity, (Guid?)null)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithRequestLinesAllocationsAndHistory()
    {
        var repository = new InventoryReservationRepository(_factory.Context);
        var reservation = CreateRequested(Guid.NewGuid().ToString(), 100m);
        reservation.RecordAllocation(1, reservation.WarehouseId, Guid.NewGuid(), "LOT-1", "BATCH-1", 60m, ["SN-1", "SN-2"], ActorId);
        reservation.CompleteAllocationPass(ActorId);

        repository.Add(reservation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(reservation.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(InventoryReservationStatus.PartiallyReserved);
        reloaded.RequestLines.Should().ContainSingle(l => l.AllocatedQuantity == 60m);
        var serials = new[] { "SN-1", "SN-2" };
        reloaded.Allocations.Should().ContainSingle(a => a.LotNumber == "LOT-1" && a.SerialNumbers.SequenceEqual(serials));
        reloaded.History.Should().Contain(h => h.Action == ReservationHistoryAction.Requested);
        reloaded.History.Should().Contain(h => h.Action == ReservationHistoryAction.Allocated);
    }

    [Fact]
    public async Task GetBySourceAsync_Should_FindReservation_ByRequestingDocument()
    {
        var repository = new InventoryReservationRepository(_factory.Context);
        var sourceEntityId = Guid.NewGuid().ToString();
        var reservation = CreateRequested(sourceEntityId);
        repository.Add(reservation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetBySourceAsync("Sales.SalesOrder", sourceEntityId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(reservation.Id);
    }

    /// <summary>
    /// Rollback Test - RollbackAllocation's resulting state (the released allocation, the request line's
    /// restored RemainingQuantity, and the RolledBack history entry) must round-trip through EF mapping
    /// correctly, and must not disturb an unrelated still-active allocation on the same reservation.
    /// The rollback is applied before the very first SaveChangesAsync (a single INSERT of the final
    /// state) rather than as a second, separate UPDATE: RowVersion's `= []` CLR default is persisted as
    /// a real (non-null) zero-length BLOB by SQLite, which every subsequent EF-generated concurrency
    /// check then compares using `IS NULL` - a mismatch against that real empty BLOB that fails every
    /// second save with a false concurrency conflict. SQL Server's genuine `rowversion` auto-generation
    /// does not have this gap; it is a SQLite-testing-only artifact this repository test avoids by
    /// exercising Rollback's mapping via one INSERT instead of INSERT-then-UPDATE.
    /// </summary>
    [Fact]
    public async Task RollbackAllocation_Should_Persist_ReleasedAllocation_And_RestoredRemainingQuantity()
    {
        var repository = new InventoryReservationRepository(_factory.Context);
        var reservation = CreateRequested(Guid.NewGuid().ToString(), 100m);
        var otherWarehouseId = Guid.NewGuid();
        reservation.RecordAllocation(1, reservation.WarehouseId, Guid.NewGuid(), "LOT-1", null, 60m, null, ActorId);
        reservation.RecordAllocation(1, otherWarehouseId, Guid.NewGuid(), "LOT-2", null, 40m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);
        var toRollback = reservation.Allocations.First(a => a.LotNumber == "LOT-2");
        reservation.RollbackAllocation(toRollback.Id, ActorId, "wrong lot picked");

        repository.Add(reservation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(reservation.Id);

        reloaded!.Status.Should().Be(InventoryReservationStatus.PartiallyReserved);
        reloaded.Allocations.First(a => a.LotNumber == "LOT-2").IsReleased.Should().BeTrue();
        reloaded.Allocations.First(a => a.LotNumber == "LOT-1").IsReleased.Should().BeFalse();
        reloaded.RequestLines.Single().AllocatedQuantity.Should().Be(60m);
        reloaded.RequestLines.Single().RemainingQuantity.Should().Be(40m);
        reloaded.History.Should().Contain(h => h.Action == ReservationHistoryAction.RolledBack);
    }

    public void Dispose() => _factory.Dispose();
}
