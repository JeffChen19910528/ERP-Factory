using ERP.Modules.Purchase.Domain.PurchaseReturns;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PurchaseReturnAggregate = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class PurchaseReturnTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid GoodsReceiptId = Guid.NewGuid();
    private static readonly Guid PurchaseOrderId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid SourceLineId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly DateOnly ReturnDate = new(2026, 8, 1);

    private static PurchaseReturnLineInput[] OneLine(decimal quantity = 4m) =>
        [new PurchaseReturnLineInput(SourceLineId, ProductId, WarehouseId, quantity, "LOT-1", "BATCH-1", null)];

    private static PurchaseReturnAggregate CreateReturn(PurchaseReturnLineInput[]? lines = null, string returnReason = "Damaged in transit") =>
        PurchaseReturnAggregate.Create(
            TenantId, CompanyId, "ret-001", GoodsReceiptId, PurchaseOrderId, SupplierId, returnReason, ReturnDate, "remark",
            lines ?? OneLine(), ActorId);

    [Fact]
    public void Create_Should_CreateDraftPurchaseReturn()
    {
        var purchaseReturn = CreateReturn();

        purchaseReturn.Code.Should().Be("RET-001");
        purchaseReturn.Status.Should().Be(PurchaseReturnStatus.Draft);
        purchaseReturn.Lines.Should().ContainSingle(l => l.ProductId == ProductId && l.Quantity == 4m);
        purchaseReturn.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "PurchaseReturnCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => CreateReturn(lines: []))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_NO_LINES");

    [Fact]
    public void Create_Should_Throw_When_ReturnReasonMissing() =>
        FluentActions.Invoking(() => CreateReturn(returnReason: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_REASON_REQUIRED");

    [Fact]
    public void Submit_Should_TransitionToSubmitted()
    {
        var purchaseReturn = CreateReturn();

        purchaseReturn.Submit(ActorId);

        purchaseReturn.Status.Should().Be(PurchaseReturnStatus.Submitted);
        purchaseReturn.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseReturnSubmitted");
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var purchaseReturn = CreateReturn();
        purchaseReturn.Submit(ActorId);

        FluentActions.Invoking(() => purchaseReturn.Submit(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_NOT_EDITABLE");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var purchaseReturn = CreateReturn();

        FluentActions.Invoking(() => purchaseReturn.AttachWorkflowInstance(Guid.NewGuid(), ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_INVALID_TRANSITION");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted()
    {
        var purchaseReturn = CreateReturn();

        FluentActions.Invoking(() => purchaseReturn.Approve(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_INVALID_TRANSITION");
    }

    [Fact]
    public void Approve_Should_TransitionToApproved_And_NotYetBeReturned()
    {
        var purchaseReturn = CreateReturn();
        purchaseReturn.Submit(ActorId);

        purchaseReturn.Approve(ActorId);

        purchaseReturn.Status.Should().Be(PurchaseReturnStatus.Approved);
        purchaseReturn.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseReturnApproved");
        purchaseReturn.DomainEvents.Should().NotContain(e => e.GetType().Name == "PurchaseReturnReturned");
    }

    [Fact]
    public void MarkReturned_Should_Throw_When_NotApproved()
    {
        var purchaseReturn = CreateReturn();
        purchaseReturn.Submit(ActorId);

        FluentActions.Invoking(() => purchaseReturn.MarkReturned(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkReturned_Should_TransitionToReturned()
    {
        var purchaseReturn = CreateReturn();
        purchaseReturn.Submit(ActorId);
        purchaseReturn.Approve(ActorId);

        purchaseReturn.MarkReturned(ActorId);

        purchaseReturn.Status.Should().Be(PurchaseReturnStatus.Returned);
        purchaseReturn.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseReturnReturned");
    }

    [Theory]
    [InlineData(PurchaseReturnStatus.Draft)]
    [InlineData(PurchaseReturnStatus.Submitted)]
    [InlineData(PurchaseReturnStatus.Approved)]
    public void Cancel_Should_Succeed_FromDraftSubmittedOrApproved(PurchaseReturnStatus status)
    {
        var purchaseReturn = CreateReturn();
        if (status is PurchaseReturnStatus.Submitted or PurchaseReturnStatus.Approved)
        {
            purchaseReturn.Submit(ActorId);
        }

        if (status == PurchaseReturnStatus.Approved)
        {
            purchaseReturn.Approve(ActorId);
        }

        purchaseReturn.Cancel(ActorId);

        purchaseReturn.Status.Should().Be(PurchaseReturnStatus.Cancelled);
        purchaseReturn.DomainEvents.Should().Contain(e => e.GetType().Name == "PurchaseReturnCancelled");
    }

    [Fact]
    public void Cancel_Should_Throw_When_Returned()
    {
        var purchaseReturn = CreateReturn();
        purchaseReturn.Submit(ActorId);
        purchaseReturn.Approve(ActorId);
        purchaseReturn.MarkReturned(ActorId);

        FluentActions.Invoking(() => purchaseReturn.Cancel(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("PURCHASE_RETURN_INVALID_TRANSITION");
    }
}
