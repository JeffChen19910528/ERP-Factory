using ERP.Modules.Inventory.Domain.Reservations;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using ReservationAggregate = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class InventoryReservationTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static ReservationAggregate CreateRequested(decimal quantity = 100m) =>
        ReservationAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Sales.SalesOrder", Guid.NewGuid().ToString(), WarehouseId,
            priority: 0, expiresAt: null, [(ProductId, quantity, (Guid?)null)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => ReservationAggregate.Create(
                Guid.NewGuid(), Guid.NewGuid(), "Sales.SalesOrder", Guid.NewGuid().ToString(), WarehouseId, 0, null,
                [], ActorId))
            .Should().Throw<DomainException>();

    [Fact]
    public void CompleteAllocationPass_Should_BeReserved_When_EveryLineFullyAllocated()
    {
        var reservation = CreateRequested(100m);

        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        reservation.Status.Should().Be(InventoryReservationStatus.Reserved);
        reservation.RequestLines.Single().RemainingQuantity.Should().Be(0m);
    }

    [Fact]
    public void CompleteAllocationPass_Should_BePartiallyReserved_When_LineNotFullyAllocated()
    {
        var reservation = CreateRequested(100m);

        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 40m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        reservation.Status.Should().Be(InventoryReservationStatus.PartiallyReserved);
        reservation.RequestLines.Single().RemainingQuantity.Should().Be(60m);
    }

    [Fact]
    public void RecordAllocation_Should_SupportMultipleWarehouses_ForTheSameLine()
    {
        var reservation = CreateRequested(100m);
        var otherWarehouseId = Guid.NewGuid();

        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 60m, null, ActorId);
        reservation.RecordAllocation(1, otherWarehouseId, Guid.NewGuid(), "LOT-2", null, 40m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        reservation.Status.Should().Be(InventoryReservationStatus.Reserved);
        reservation.Allocations.Should().HaveCount(2);
        reservation.Allocations.Select(a => a.WarehouseId).Should().Contain([WarehouseId, otherWarehouseId]);
    }

    [Fact]
    public void Release_Should_MarkEveryActiveAllocation_Released_And_ZeroOutAllocatedQuantity()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        reservation.Release(ActorId, "Sales Order cancelled.");

        reservation.Status.Should().Be(InventoryReservationStatus.Released);
        reservation.Allocations.Should().OnlyContain(a => a.IsReleased);
        reservation.RequestLines.Single().AllocatedQuantity.Should().Be(0m);
    }

    [Fact]
    public void Cancel_Then_ReleaseAgain_Should_Throw_BecauseReservationIsNoLongerActive()
    {
        var reservation = CreateRequested(100m);
        reservation.Cancel(ActorId, "no longer needed");

        FluentActions.Invoking(() => reservation.Release(ActorId, "too late"))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("RESERVATION_NOT_ACTIVE");
    }

    [Fact]
    public void Expire_Should_ReleaseAllocations_And_SetExpiredStatus()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        reservation.Expire(ActorId);

        reservation.Status.Should().Be(InventoryReservationStatus.Expired);
        reservation.Allocations.Should().OnlyContain(a => a.IsReleased);
    }

    [Fact]
    public void RollbackAllocation_Should_ReleaseOnlyThatAllocation_And_RestoreLineRemainingQuantity()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 60m, null, ActorId);
        var otherWarehouseId = Guid.NewGuid();
        reservation.RecordAllocation(1, otherWarehouseId, Guid.NewGuid(), "LOT-2", null, 40m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);

        var toRollback = reservation.Allocations.First(a => a.LotNumber == "LOT-2");
        reservation.RollbackAllocation(toRollback.Id, ActorId, "wrong lot picked");

        reservation.Status.Should().Be(InventoryReservationStatus.PartiallyReserved);
        reservation.Allocations.First(a => a.Id == toRollback.Id).IsReleased.Should().BeTrue();
        reservation.Allocations.First(a => a.LotNumber == "LOT-1").IsReleased.Should().BeFalse();
        reservation.RequestLines.Single().AllocatedQuantity.Should().Be(60m);
        reservation.RequestLines.Single().RemainingQuantity.Should().Be(40m);
    }

    [Fact]
    public void RollbackAllocation_Should_Throw_When_AllocationAlreadyReleased()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        var allocation = reservation.Allocations.Single();
        reservation.RollbackAllocation(allocation.Id, ActorId, "first rollback");

        FluentActions.Invoking(() => reservation.RollbackAllocation(allocation.Id, ActorId, "second rollback"))
            .Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void FulfillAllocation_Should_RecordPartialFulfillment_WithoutRestoringRequestLineRemaining()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);
        var allocation = reservation.Allocations.Single();

        reservation.FulfillAllocation(allocation.Id, 60m, ActorId);

        allocation.FulfilledQuantity.Should().Be(60m);
        allocation.RemainingToFulfill.Should().Be(40m);
        allocation.IsFulfilled.Should().BeFalse();
        reservation.RequestLines.Single().RemainingQuantity.Should().Be(0m, "a fulfilled quantity genuinely left stock - it must not become re-requestable");
        reservation.History.Should().Contain(h => h.Action == ReservationHistoryAction.Fulfilled);
    }

    [Fact]
    public void FulfillAllocation_Should_Throw_When_ExceedingRemainingToFulfill()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);
        var allocation = reservation.Allocations.Single();

        FluentActions.Invoking(() => reservation.FulfillAllocation(allocation.Id, 101m, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("RESERVATION_FULFILLMENT_INVALID");
    }

    [Fact]
    public void CompleteFulfillment_Should_ReleaseOnlyTheUnfulfilledRemainder_And_MarkReservationFulfilled()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);
        var allocation = reservation.Allocations.Single();
        reservation.FulfillAllocation(allocation.Id, 60m, ActorId);

        reservation.CompleteFulfillment(ActorId, "Shipment completed.");

        reservation.Status.Should().Be(InventoryReservationStatus.Fulfilled);
        allocation.IsReleased.Should().BeTrue("the 40 units never shipped must be released back to available stock");
        reservation.RequestLines.Single().AllocatedQuantity.Should().Be(60m, "only the fulfilled 60 remain counted as allocated");
    }

    [Fact]
    public void CompleteFulfillment_Should_BeSafe_When_EveryAllocationAlreadyFullyFulfilled()
    {
        var reservation = CreateRequested(100m);
        reservation.RecordAllocation(1, WarehouseId, Guid.NewGuid(), "LOT-1", null, 100m, null, ActorId);
        reservation.CompleteAllocationPass(ActorId);
        var allocation = reservation.Allocations.Single();
        reservation.FulfillAllocation(allocation.Id, 100m, ActorId);

        reservation.CompleteFulfillment(ActorId, "Shipment completed.");

        reservation.Status.Should().Be(InventoryReservationStatus.Fulfilled);
        allocation.IsReleased.Should().BeFalse("a fully-fulfilled allocation was never released - it was consumed, not returned to available stock");
    }
}
