using ERP.Modules.Inventory.Domain.Stock;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class StockItemTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static StockItem CreateReceived(decimal quantity = 100m) =>
        StockItem.Receive(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "LOT-1", "BATCH-1",
            expirationDate: null, receivedDate: DateOnly.FromDateTime(DateTime.UtcNow), quantity, ActorId);

    [Fact]
    public void Receive_Should_SetOnHand_And_LeaveReservedAtZero()
    {
        var stockItem = CreateReceived(100m);

        stockItem.OnHandQuantity.Should().Be(100m);
        stockItem.ReservedQuantity.Should().Be(0m);
        stockItem.AvailableQuantity.Should().Be(100m);
    }

    [Fact]
    public void Receive_Should_Throw_When_QuantityIsNotPositive() =>
        FluentActions.Invoking(() => StockItem.Receive(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null,
                DateOnly.FromDateTime(DateTime.UtcNow), 0m, ActorId))
            .Should().Throw<DomainException>();

    [Fact]
    public void Reserve_Should_IncreaseReserved_ButNeverTouchOnHand()
    {
        var stockItem = CreateReceived(100m);

        stockItem.Reserve(40m, ActorId);

        stockItem.OnHandQuantity.Should().Be(100m, "reservation must never decrease On-Hand Quantity");
        stockItem.ReservedQuantity.Should().Be(40m);
        stockItem.AvailableQuantity.Should().Be(60m);
    }

    [Fact]
    public void Reserve_Should_Throw_When_ExceedingAvailableQuantity()
    {
        var stockItem = CreateReceived(50m);

        FluentActions.Invoking(() => stockItem.Reserve(51m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("INSUFFICIENT_AVAILABLE_QUANTITY");
    }

    [Fact]
    public void Reserve_Should_PreventOverselling_AcrossMultipleReservations()
    {
        var stockItem = CreateReceived(100m);

        stockItem.Reserve(60m, ActorId);

        FluentActions.Invoking(() => stockItem.Reserve(60m, ActorId))
            .Should().Throw<BusinessRuleViolationException>("only 40 remains available after the first 60 were reserved");
    }

    [Fact]
    public void ReleaseReservation_Should_RestoreAvailableQuantity()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(40m, ActorId);

        stockItem.ReleaseReservation(40m, ActorId);

        stockItem.ReservedQuantity.Should().Be(0m);
        stockItem.AvailableQuantity.Should().Be(100m);
    }

    [Fact]
    public void ReleaseReservation_Should_Throw_When_ExceedingReservedQuantity()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(20m, ActorId);

        FluentActions.Invoking(() => stockItem.ReleaseReservation(21m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("RESERVATION_RELEASE_EXCEEDS_RESERVED");
    }

    [Fact]
    public void AdjustOnHand_Should_Throw_When_ResultWouldDropBelowReserved()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(80m, ActorId);

        FluentActions.Invoking(() => stockItem.AdjustOnHand(-30m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_BELOW_RESERVED");
    }

    [Fact]
    public void Issue_Should_DecreaseBoth_OnHandAndReserved_ByTheSameAmount()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(40m, ActorId);

        stockItem.Issue(25m, ActorId);

        stockItem.OnHandQuantity.Should().Be(75m, "Shipment shall decrease On-Hand Quantity");
        stockItem.ReservedQuantity.Should().Be(15m, "Shipment shall consume Reserved Quantity");
        stockItem.AvailableQuantity.Should().Be(60m, "Available is unaffected - the stock left the warehouse, it did not become available again");
    }

    [Fact]
    public void Issue_Should_Throw_When_ExceedingReservedQuantity()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(20m, ActorId);

        FluentActions.Invoking(() => stockItem.Issue(21m, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ISSUE_EXCEEDS_RESERVED");
    }

    [Fact]
    public void Issue_Should_Throw_When_QuantityIsNotPositive()
    {
        var stockItem = CreateReceived(100m);
        stockItem.Reserve(20m, ActorId);

        FluentActions.Invoking(() => stockItem.Issue(0m, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("STOCK_ISSUE_QUANTITY_INVALID");
    }
}
