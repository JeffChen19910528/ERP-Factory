using ERP.Modules.Sales.Domain.SalesOrders;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class SalesOrderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();

    private static SalesOrderAggregate CreateOrder(DateOnly? orderDate = null, DateOnly? deliveryDate = null) =>
        SalesOrderAggregate.Create(
            TenantId, CompanyId, "so-001", CustomerId, WarehouseId, CurrencyId, null, 1.0m,
            orderDate ?? new DateOnly(2026, 1, 1), deliveryDate ?? new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);

    [Fact]
    public void Create_Should_CreateDraftOrder()
    {
        var order = CreateOrder();

        order.Code.Should().Be("SO-001");
        order.Status.Should().Be(SalesOrderStatus.Draft);
    }

    [Fact]
    public void Create_Should_Throw_When_DeliveryBeforeOrderDate()
    {
        var act = () => CreateOrder(new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 1));

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SALES_ORDER_DELIVERY_BEFORE_ORDER_DATE");
    }

    [Fact]
    public void AddLine_Should_ComputeLineTotal()
    {
        var order = CreateOrder();

        order.AddLine(Guid.NewGuid(), 5m, 200m, 25m, null, null, null, ActorId);

        order.Lines.Single().LineTotal.Should().Be(750m);
        order.TotalAmount.Should().Be(750m);
    }

    [Fact]
    public void AddLine_Should_Throw_When_ProductDuplicated()
    {
        var order = CreateOrder();
        var productId = Guid.NewGuid();
        order.AddLine(productId, 1m, 10m, 0m, null, null, null, ActorId);

        var act = () => order.AddLine(productId, 2m, 20m, 0m, null, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_PRODUCT_DUPLICATE");
    }

    [Fact]
    public void AddLine_Should_Throw_When_QuantityInvalid()
    {
        var order = CreateOrder();

        var act = () => order.AddLine(Guid.NewGuid(), 0m, 10m, 0m, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SALES_ORDER_LINE_QUANTITY_INVALID");
    }

    [Fact]
    public void AddLine_Should_Throw_When_DiscountOutOfRange()
    {
        var order = CreateOrder();

        var act = () => order.AddLine(Guid.NewGuid(), 1m, 10m, 101m, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SALES_ORDER_LINE_DISCOUNT_INVALID");
    }

    [Fact]
    public void ConfirmCreated_Should_Throw_When_NoLines()
    {
        var order = CreateOrder();

        var act = () => order.ConfirmCreated();

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_NO_LINES");
    }

    [Fact]
    public void ConfirmCreated_Should_RaiseSalesOrderCreated()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 10m, 0m, null, null, null, ActorId);

        order.ConfirmCreated();

        order.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SalesOrderCreated");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughApprovalToClosed()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, null, ActorId);

        order.Submit(ActorId);
        order.Status.Should().Be(SalesOrderStatus.PendingApproval);

        order.Approve(ActorId);
        order.Status.Should().Be(SalesOrderStatus.Approved);

        order.Close(ActorId);
        order.Status.Should().Be(SalesOrderStatus.Closed);
        order.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var order = CreateOrder();

        var act = () => order.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCancelled()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, null, ActorId);
        order.Cancel(ActorId);

        var act = () => order.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void Close_Should_Throw_When_NotApproved()
    {
        var order = CreateOrder();

        var act = () => order.Close(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void Recall_Should_ReturnToDraft_FromPendingApproval()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, null, ActorId);
        order.Submit(ActorId);

        order.Recall(ActorId);

        order.Status.Should().Be(SalesOrderStatus.Draft);
    }

    [Fact]
    public void Recall_Should_ReturnToDraft_FromRejected()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, null, ActorId);
        order.Submit(ActorId);
        order.Reject("Too expensive", ActorId);

        order.Recall(ActorId);

        order.Status.Should().Be(SalesOrderStatus.Draft);
    }

    [Fact]
    public void Recall_Should_Throw_When_Draft()
    {
        var order = CreateOrder();

        var act = () => order.Recall(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_ORDER_INVALID_TRANSITION");
    }

    [Fact]
    public void SetDocumentDiscount_Should_ApplyToTotalAmount()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 1000m, 0m, null, null, null, ActorId);

        order.SetDocumentDiscount(10m, ActorId);

        order.LinesSubtotal.Should().Be(1000m);
        order.TotalAmount.Should().Be(900m);
    }

    [Fact]
    public void SetDocumentDiscount_Should_Throw_When_OutOfRange()
    {
        var order = CreateOrder();

        var act = () => order.SetDocumentDiscount(101m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SALES_ORDER_DOCUMENT_DISCOUNT_INVALID");
    }

    [Fact]
    public void ApplyLineTax_Should_AddToTotalAmount()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), 1m, 1000m, 0m, null, null, null, ActorId);
        var lineId = order.Lines.Single().Id;

        order.ApplyLineTax(lineId, 50m, ActorId);

        order.Lines.Single().TaxAmount.Should().Be(50m);
        order.TotalAmount.Should().Be(1050m);
    }
}
