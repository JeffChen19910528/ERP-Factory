using ERP.Modules.Purchase.Domain.GoodsReceipts;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using GoodsReceiptAggregate = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class GoodsReceiptTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid PurchaseOrderId = Guid.NewGuid();
    private static readonly Guid SourceLineId = Guid.NewGuid();
    private static readonly Guid ReceiverId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly DateOnly ReceiptDate = new(2026, 7, 20);

    private static GoodsReceiptLineInput[] OneLine(decimal quantity = 5m) =>
        [new GoodsReceiptLineInput(SourceLineId, ProductId, WarehouseId, quantity, "LOT-1", "BATCH-1", ["SN-1"], null)];

    private static GoodsReceiptAggregate CreateReceipt(GoodsReceiptLineInput[]? lines = null) =>
        GoodsReceiptAggregate.Create(
            TenantId, CompanyId, "gr-001", PurchaseOrderId, ReceiverId, "Rita Receiver", ReceiptDate, "remark",
            lines ?? OneLine(), ActorId);

    [Fact]
    public void Create_Should_CreateDraftGoodsReceipt()
    {
        var receipt = CreateReceipt();

        receipt.Code.Should().Be("GR-001");
        receipt.Status.Should().Be(GoodsReceiptStatus.Draft);
        receipt.InspectionStatus.Should().Be(GoodsReceiptInspectionStatus.Pending);
        receipt.Lines.Should().ContainSingle(l => l.ProductId == ProductId && l.Quantity == 5m);
        receipt.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "GoodsReceiptCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => CreateReceipt(lines: []))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_NO_LINES");

    [Fact]
    public void Create_Should_Throw_When_ReceiverMissing() =>
        FluentActions.Invoking(() => GoodsReceiptAggregate.Create(
                TenantId, CompanyId, "gr-002", PurchaseOrderId, Guid.Empty, "Rita", ReceiptDate, null, OneLine(), ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_RECEIVER_REQUIRED");

    [Fact]
    public void RecordInspection_Should_Succeed_WhileDraft()
    {
        var receipt = CreateReceipt();

        receipt.RecordInspection(GoodsReceiptInspectionStatus.Passed, ActorId);

        receipt.InspectionStatus.Should().Be(GoodsReceiptInspectionStatus.Passed);
    }

    [Fact]
    public void RecordInspection_Should_Throw_When_NotDraft()
    {
        var receipt = CreateReceipt();
        receipt.Submit(ActorId);

        FluentActions.Invoking(() => receipt.RecordInspection(GoodsReceiptInspectionStatus.Passed, ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_NOT_EDITABLE");
    }

    [Fact]
    public void Submit_Should_TransitionToSubmitted()
    {
        var receipt = CreateReceipt();

        receipt.Submit(ActorId);

        receipt.Status.Should().Be(GoodsReceiptStatus.Submitted);
        receipt.DomainEvents.Should().Contain(e => e.GetType().Name == "GoodsReceiptSubmitted");
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var receipt = CreateReceipt();
        receipt.Submit(ActorId);

        FluentActions.Invoking(() => receipt.Submit(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_NOT_EDITABLE");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var receipt = CreateReceipt();

        FluentActions.Invoking(() => receipt.AttachWorkflowInstance(Guid.NewGuid(), ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkReceived_Should_Throw_When_NotSubmitted()
    {
        var receipt = CreateReceipt();

        FluentActions.Invoking(() => receipt.MarkReceived(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkReceived_Should_TransitionToReceived()
    {
        var receipt = CreateReceipt();
        receipt.Submit(ActorId);

        receipt.MarkReceived(ActorId);

        receipt.Status.Should().Be(GoodsReceiptStatus.Received);
        receipt.DomainEvents.Should().Contain(e => e.GetType().Name == "GoodsReceiptReceived");
    }

    [Theory]
    [InlineData(GoodsReceiptStatus.Draft)]
    [InlineData(GoodsReceiptStatus.Submitted)]
    public void Cancel_Should_Succeed_FromDraftOrSubmitted(GoodsReceiptStatus status)
    {
        var receipt = CreateReceipt();
        if (status == GoodsReceiptStatus.Submitted)
        {
            receipt.Submit(ActorId);
        }

        receipt.Cancel(ActorId);

        receipt.Status.Should().Be(GoodsReceiptStatus.Cancelled);
        receipt.DomainEvents.Should().Contain(e => e.GetType().Name == "GoodsReceiptCancelled");
    }

    [Fact]
    public void Cancel_Should_Throw_When_Received()
    {
        var receipt = CreateReceipt();
        receipt.Submit(ActorId);
        receipt.MarkReceived(ActorId);

        FluentActions.Invoking(() => receipt.Cancel(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("GOODS_RECEIPT_INVALID_TRANSITION");
    }
}
