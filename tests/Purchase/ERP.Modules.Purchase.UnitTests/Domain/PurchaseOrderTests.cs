using ERP.Modules.Purchase.Domain.PurchaseOrders;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PurchaseOrderAggregate = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class PurchaseOrderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SourceSupplierQuotationId = Guid.NewGuid();
    private static readonly Guid SourceLineId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid BuyerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly DateOnly ExpectedDeliveryDate = new(2026, 2, 1);

    private static PurchaseOrderLineInput[] OneLine() => [new PurchaseOrderLineInput(SourceLineId, ProductId, WarehouseId, 5m, 10m, 0m, null)];

    private static PurchaseOrderAggregate CreateOrder(
        PurchaseOrderLineInput[]? lines = null, Guid? previousId = null, Guid? sourceSupplierQuotationId = null) =>
        PurchaseOrderAggregate.Create(
            TenantId, CompanyId, "po-001", sourceSupplierQuotationId ?? SourceSupplierQuotationId, SupplierId, BuyerId,
            "Jane Buyer", CurrencyId, 1.0m, ExpectedDeliveryDate, "FOB", "Net 30", "remark", lines ?? OneLine(), ActorId, previousId);

    [Fact]
    public void Create_Should_CreateDraftPurchaseOrder()
    {
        var order = CreateOrder();

        order.Code.Should().Be("PO-001");
        order.Status.Should().Be(PurchaseOrderStatus.Draft);
        order.SourceSupplierQuotationId.Should().Be(SourceSupplierQuotationId);
        order.Lines.Should().ContainSingle(l => l.ProductId == ProductId && l.Quantity == 5m);
        order.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "PurchaseOrderCreated");
    }

    [Fact]
    public void Create_Should_CreateManualPurchaseOrder_When_NoSourceQuotation()
    {
        var order = PurchaseOrderAggregate.Create(
            TenantId, CompanyId, "po-manual", null, SupplierId, BuyerId, "Jane Buyer", CurrencyId, 1.0m,
            ExpectedDeliveryDate, "FOB", "Net 30", "remark",
            [new PurchaseOrderLineInput(null, ProductId, WarehouseId, 3m, 20m, 10m, null)], ActorId);

        order.SourceSupplierQuotationId.Should().BeNull();
        order.Lines.Should().ContainSingle(l => l.SourceSupplierQuotationLineId == null);
    }

    [Fact]
    public void Create_Should_RaiseRevisionCreated_When_PreviousIdProvided()
    {
        var previousId = Guid.NewGuid();

        var order = CreateOrder(previousId: previousId);

        order.PreviousPurchaseOrderId.Should().Be(previousId);
        order.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseOrderRevisionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => CreateOrder(lines: []);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_NO_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_DuplicateProduct()
    {
        PurchaseOrderLineInput[] lines =
        [
            new PurchaseOrderLineInput(SourceLineId, ProductId, WarehouseId, 1m, 10m, 0m, null),
            new PurchaseOrderLineInput(Guid.NewGuid(), ProductId, WarehouseId, 2m, 12m, 0m, null)
        ];

        var act = () => CreateOrder(lines: lines);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_LINE_DUPLICATE");
    }

    [Fact]
    public void Create_Should_Throw_When_BuyerMissing()
    {
        var act = () => PurchaseOrderAggregate.Create(
            TenantId, CompanyId, "po-002", null, SupplierId, Guid.Empty, "Jane", CurrencyId, 1.0m,
            ExpectedDeliveryDate, null, null, null, OneLine(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_BUYER_REQUIRED");
    }

    [Fact]
    public void Submit_Should_TransitionToSubmitted()
    {
        var order = CreateOrder();

        order.Submit(ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Submitted);
        order.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseOrderSubmitted");
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var order = CreateOrder();
        order.Submit(ActorId);

        var act = () => order.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_NOT_EDITABLE");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var order = CreateOrder();

        var act = () => order.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted()
    {
        var order = CreateOrder();

        var act = () => order.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void Approve_Should_TransitionToApproved()
    {
        var order = CreateOrder();
        order.Submit(ActorId);

        order.Approve(ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Approved);
        order.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseOrderApproved");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var order = CreateOrder();
        order.Submit(ActorId);

        var act = () => order.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected()
    {
        var order = CreateOrder();
        order.Submit(ActorId);

        order.Reject("Too expensive", ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Rejected);
        order.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseOrderRejected");
    }

    [Theory]
    [InlineData(PurchaseOrderStatus.Draft)]
    [InlineData(PurchaseOrderStatus.Submitted)]
    [InlineData(PurchaseOrderStatus.Approved)]
    public void Cancel_Should_Succeed_FromDraftSubmittedOrApproved(PurchaseOrderStatus status)
    {
        var order = CreateOrder();
        if (status is PurchaseOrderStatus.Submitted or PurchaseOrderStatus.Approved)
        {
            order.Submit(ActorId);
        }

        if (status == PurchaseOrderStatus.Approved)
        {
            order.Approve(ActorId);
        }

        order.Cancel(ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Rejected()
    {
        var order = CreateOrder();
        order.Submit(ActorId);
        order.Reject("no", ActorId);

        var act = () => order.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkSupersededByRevision_Should_Throw_When_Draft()
    {
        var order = CreateOrder();

        var act = () => order.MarkSupersededByRevision(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_ORDER_REVISION_INVALID_SOURCE");
    }

    [Fact]
    public void MarkSupersededByRevision_Should_CancelSubmittedOrder()
    {
        var order = CreateOrder();
        order.Submit(ActorId);

        order.MarkSupersededByRevision(ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Cancelled);
    }

    [Fact]
    public void MarkSupersededByRevision_Should_BeIdempotent_When_AlreadyCancelled()
    {
        var order = CreateOrder();
        order.Cancel(ActorId);
        order.ClearDomainEvents();

        order.MarkSupersededByRevision(ActorId);

        order.Status.Should().Be(PurchaseOrderStatus.Cancelled);
        order.DomainEvents.Should().BeEmpty();
    }
}
