using ERP.Modules.Inventory.Domain.StockTransfers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class StockTransferTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid SourceWarehouseId = Guid.NewGuid();
    private static readonly Guid DestinationWarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransferDate = new(2026, 7, 20);

    private static StockTransferAggregate CreateTransfer(string code = "trf-1", string reason = "Rebalancing stock") =>
        StockTransferAggregate.Create(
            TenantId, CompanyId, code, SourceWarehouseId, DestinationWarehouseId, reason, TransferDate, ActorId, "Alice",
            "remark", [new StockTransferLineInput(ProductId, "LOT-1", "BATCH-1", "ZONE-A", "ZONE-B", 5m, null)], ActorId);

    [Fact]
    public void Create_Should_UppercaseCode_And_SetDraftStatus()
    {
        var transfer = CreateTransfer();

        transfer.Code.Should().Be("TRF-1");
        transfer.Status.Should().Be(StockTransferStatus.Draft);
        transfer.Lines.Should().ContainSingle();
        transfer.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "StockTransferCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => StockTransferAggregate.Create(
                TenantId, CompanyId, "trf-2", SourceWarehouseId, DestinationWarehouseId, "reason", TransferDate, ActorId,
                "Alice", null, [], ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_NO_LINES");

    [Fact]
    public void Create_Should_Throw_When_ReasonMissing() =>
        FluentActions.Invoking(() => CreateTransfer(reason: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_REASON_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_SourceEqualsDestinationWarehouse() =>
        FluentActions.Invoking(() => StockTransferAggregate.Create(
                TenantId, CompanyId, "trf-3", SourceWarehouseId, SourceWarehouseId, "reason", TransferDate, ActorId,
                "Alice", null, [new StockTransferLineInput(ProductId, null, null, null, null, 5m, null)], ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_SAME_WAREHOUSE");

    [Fact]
    public void Create_Should_Throw_When_LineQuantityIsNotPositive() =>
        FluentActions.Invoking(() => StockTransferAggregate.Create(
                TenantId, CompanyId, "trf-4", SourceWarehouseId, DestinationWarehouseId, "reason", TransferDate, ActorId,
                "Alice", null, [new StockTransferLineInput(ProductId, null, null, null, null, 0m, null)], ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_LINE_QUANTITY_INVALID");

    [Fact]
    public void Submit_Should_Succeed_FromDraft()
    {
        var transfer = CreateTransfer();

        transfer.Submit(ActorId);

        transfer.Status.Should().Be(StockTransferStatus.Submitted);
        transfer.DomainEvents.Should().Contain(e => e.GetType().Name == "StockTransferSubmitted");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted() =>
        FluentActions.Invoking(() => CreateTransfer().Approve(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_INVALID_TRANSITION");

    [Fact]
    public void Complete_Should_Throw_When_NotApproved() =>
        FluentActions.Invoking(() => CreateTransfer().Complete(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_INVALID_TRANSITION");

    [Fact]
    public void FullLifecycle_Should_ReachCompleted()
    {
        var transfer = CreateTransfer();
        transfer.Submit(ActorId);
        transfer.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        transfer.Approve(ActorId);
        transfer.Complete(ActorId);

        transfer.Status.Should().Be(StockTransferStatus.Completed);
        transfer.DomainEvents.Should().Contain(e => e.GetType().Name == "StockTransferCompleted");
    }

    [Theory]
    [InlineData(StockTransferStatus.Draft)]
    [InlineData(StockTransferStatus.Submitted)]
    [InlineData(StockTransferStatus.Approved)]
    public void Cancel_Should_Succeed_From_DraftSubmittedOrApproved(StockTransferStatus status)
    {
        var transfer = CreateTransfer();
        if (status is StockTransferStatus.Submitted or StockTransferStatus.Approved)
        {
            transfer.Submit(ActorId);
        }

        if (status == StockTransferStatus.Approved)
        {
            transfer.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
            transfer.Approve(ActorId);
        }

        transfer.Cancel(ActorId);

        transfer.Status.Should().Be(StockTransferStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var transfer = CreateTransfer();
        transfer.Submit(ActorId);
        transfer.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        transfer.Approve(ActorId);
        transfer.Complete(ActorId);

        FluentActions.Invoking(() => transfer.Cancel(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_TRANSFER_INVALID_TRANSITION");
    }
}
