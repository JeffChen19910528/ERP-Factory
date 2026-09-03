using ERP.Modules.Inventory.Domain.StockAdjustments;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class StockAdjustmentTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private static StockAdjustmentAggregate CreateAdjustment(string code = "adj-1", string reason = "Damaged in warehouse") =>
        StockAdjustmentAggregate.Create(
            TenantId, CompanyId, code, reason, null, null, ActorId, "Alice", "remark",
            [new StockAdjustmentLineInput(ProductId, WarehouseId, "LOT-1", "BATCH-1", StockAdjustmentDirection.Positive, 5m, null)],
            ActorId);

    [Fact]
    public void Create_Should_UppercaseCode_And_SetDraftStatus()
    {
        var adjustment = CreateAdjustment();

        adjustment.Code.Should().Be("ADJ-1");
        adjustment.Status.Should().Be(StockAdjustmentStatus.Draft);
        adjustment.Lines.Should().ContainSingle();
        adjustment.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "StockAdjustmentCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines() =>
        FluentActions.Invoking(() => StockAdjustmentAggregate.Create(
                TenantId, CompanyId, "adj-2", "reason", null, null, ActorId, "Alice", null, [], ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_NO_LINES");

    [Fact]
    public void Create_Should_Throw_When_ReasonMissing() =>
        FluentActions.Invoking(() => CreateAdjustment(reason: " "))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_REASON_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_LineQuantityIsNotPositive() =>
        FluentActions.Invoking(() => StockAdjustmentAggregate.Create(
                TenantId, CompanyId, "adj-3", "reason", null, null, ActorId, "Alice", null,
                [new StockAdjustmentLineInput(ProductId, WarehouseId, null, null, StockAdjustmentDirection.Positive, 0m, null)],
                ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_LINE_QUANTITY_INVALID");

    [Fact]
    public void Submit_Should_Succeed_FromDraft()
    {
        var adjustment = CreateAdjustment();

        adjustment.Submit(ActorId);

        adjustment.Status.Should().Be(StockAdjustmentStatus.Submitted);
        adjustment.DomainEvents.Should().Contain(e => e.GetType().Name == "StockAdjustmentSubmitted");
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var adjustment = CreateAdjustment();
        adjustment.Submit(ActorId);

        FluentActions.Invoking(() => adjustment.Submit(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_NOT_EDITABLE");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted() =>
        FluentActions.Invoking(() => CreateAdjustment().Approve(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_INVALID_TRANSITION");

    [Fact]
    public void Complete_Should_Throw_When_NotApproved() =>
        FluentActions.Invoking(() => CreateAdjustment().Complete(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_INVALID_TRANSITION");

    [Fact]
    public void FullLifecycle_Should_ReachCompleted()
    {
        var adjustment = CreateAdjustment();
        adjustment.Submit(ActorId);
        adjustment.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        adjustment.Approve(ActorId);
        adjustment.Complete(ActorId);

        adjustment.Status.Should().Be(StockAdjustmentStatus.Completed);
        adjustment.DomainEvents.Should().Contain(e => e.GetType().Name == "StockAdjustmentCompleted");
    }

    [Theory]
    [InlineData(StockAdjustmentStatus.Draft)]
    [InlineData(StockAdjustmentStatus.Submitted)]
    [InlineData(StockAdjustmentStatus.Approved)]
    public void Cancel_Should_Succeed_From_DraftSubmittedOrApproved(StockAdjustmentStatus status)
    {
        var adjustment = CreateAdjustment();
        if (status is StockAdjustmentStatus.Submitted or StockAdjustmentStatus.Approved)
        {
            adjustment.Submit(ActorId);
        }

        if (status == StockAdjustmentStatus.Approved)
        {
            adjustment.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
            adjustment.Approve(ActorId);
        }

        adjustment.Cancel(ActorId);

        adjustment.Status.Should().Be(StockAdjustmentStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyCompleted()
    {
        var adjustment = CreateAdjustment();
        adjustment.Submit(ActorId);
        adjustment.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        adjustment.Approve(ActorId);
        adjustment.Complete(ActorId);

        FluentActions.Invoking(() => adjustment.Cancel(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("STOCK_ADJUSTMENT_INVALID_TRANSITION");
    }
}
