using ERP.Modules.Purchase.Domain.PurchaseRequests;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PurchaseRequestAggregate = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class PurchaseRequestTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid DepartmentId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static PurchaseRequestAggregate CreateRequest(DateOnly? requiredDate = null, DateOnly? asOf = null) =>
        PurchaseRequestAggregate.Create(
            TenantId, CompanyId, "pr-001", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Medium,
            requiredDate ?? new DateOnly(2026, 2, 1), asOf ?? new DateOnly(2026, 1, 1), "CC-100", "BUD-2026-01", "test remark", ActorId);

    [Fact]
    public void Create_Should_CreateDraftPurchaseRequest()
    {
        var request = CreateRequest();

        request.Code.Should().Be("PR-001");
        request.Status.Should().Be(PurchaseRequestStatus.Draft);
        request.RequestedByName.Should().Be("Alice");
        request.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "PurchaseRequestCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_RequiredDateInPast()
    {
        var act = () => CreateRequest(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15));

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_REQUIRED_DATE_PAST");
    }

    [Fact]
    public void Create_Should_Throw_When_DepartmentMissing()
    {
        var act = () => PurchaseRequestAggregate.Create(
            TenantId, CompanyId, "pr-001", Guid.Empty, ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_DEPARTMENT_REQUIRED");
    }

    [Fact]
    public void AddLine_Should_AddLine()
    {
        var request = CreateRequest();
        var productId = Guid.NewGuid();

        request.AddLine(productId, "Laptops for new hires", 5m, WarehouseId, null, ActorId);

        request.Lines.Should().ContainSingle(l => l.ProductId == productId && l.Quantity == 5m);
    }

    [Fact]
    public void AddLine_Should_Throw_When_ProductDuplicated()
    {
        var request = CreateRequest();
        var productId = Guid.NewGuid();
        request.AddLine(productId, null, 5m, WarehouseId, null, ActorId);

        var act = () => request.AddLine(productId, null, 1m, WarehouseId, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_PRODUCT_DUPLICATE");
    }

    [Fact]
    public void AddLine_Should_Throw_When_QuantityInvalid()
    {
        var request = CreateRequest();

        var act = () => request.AddLine(Guid.NewGuid(), null, 0m, WarehouseId, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_LINE_QUANTITY_INVALID");
    }

    [Fact]
    public void Submit_Should_Throw_When_NoLines()
    {
        var request = CreateRequest();

        var act = () => request.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_NO_LINES");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_SetWorkflowInstanceId()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        request.AttachWorkflowInstance(workflowInstanceId, ActorId);

        request.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var request = CreateRequest();

        var act = () => request.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughApproval()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);

        request.Submit(ActorId);
        request.Status.Should().Be(PurchaseRequestStatus.Submitted);

        request.Approve(ActorId);
        request.Status.Should().Be(PurchaseRequestStatus.Approved);
        request.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseRequestApproved");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);

        var act = () => request.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);

        request.Reject("Over budget", ActorId);

        request.Status.Should().Be(PurchaseRequestStatus.Rejected);
        request.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseRequestRejected");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyRejected()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);
        request.Reject("no budget", ActorId);

        var act = () => request.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PURCHASE_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Succeed_FromDraft()
    {
        var request = CreateRequest();

        request.Cancel(ActorId);

        request.Status.Should().Be(PurchaseRequestStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Succeed_FromApproved()
    {
        var request = CreateRequest();
        request.AddLine(Guid.NewGuid(), null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);
        request.Approve(ActorId);

        request.Cancel(ActorId);

        request.Status.Should().Be(PurchaseRequestStatus.Cancelled);
    }
}
