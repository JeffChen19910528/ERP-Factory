using ERP.Modules.Sales.Domain.Quotations;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using QuotationAggregate = global::ERP.Modules.Sales.Domain.Quotations.Quotation;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class QuotationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();

    private static QuotationAggregate CreateQuotation(DateOnly? quotationDate = null, DateOnly? expiryDate = null) =>
        QuotationAggregate.Create(
            TenantId, CompanyId, "quo-001", CustomerId, WarehouseId, CurrencyId, 1.0m,
            quotationDate ?? new DateOnly(2026, 1, 1), expiryDate ?? new DateOnly(2026, 1, 31), null, null, null, ActorId);

    [Fact]
    public void Create_Should_CreateDraftQuotation()
    {
        var quotation = CreateQuotation();

        quotation.Code.Should().Be("QUO-001");
        quotation.Status.Should().Be(QuotationStatus.Draft);
        quotation.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "QuotationCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_ExpiryBeforeQuotationDate()
    {
        var act = () => CreateQuotation(new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1));

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "QUOTATION_EXPIRY_BEFORE_DATE");
    }

    [Fact]
    public void AddLine_Should_ComputeLineTotal()
    {
        var quotation = CreateQuotation();
        var productId = Guid.NewGuid();

        quotation.AddLine(productId, 10m, 100m, 10m, null, null, ActorId);

        quotation.Lines.Single().LineTotal.Should().Be(900m);
        quotation.TotalAmount.Should().Be(900m);
    }

    [Fact]
    public void AddLine_Should_Throw_When_ProductDuplicated()
    {
        var quotation = CreateQuotation();
        var productId = Guid.NewGuid();
        quotation.AddLine(productId, 10m, 100m, 0m, null, null, ActorId);

        var act = () => quotation.AddLine(productId, 5m, 50m, 0m, null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "QUOTATION_PRODUCT_DUPLICATE");
    }

    [Fact]
    public void Submit_Should_Throw_When_NoLines()
    {
        var quotation = CreateQuotation();

        var act = () => quotation.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "QUOTATION_NO_LINES");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_SetWorkflowInstanceId()
    {
        var quotation = CreateQuotation();
        quotation.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, ActorId);
        quotation.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        quotation.AttachWorkflowInstance(workflowInstanceId, ActorId);

        quotation.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var quotation = CreateQuotation();

        var act = () => quotation.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "QUOTATION_INVALID_TRANSITION");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughApprovalToConverted()
    {
        var quotation = CreateQuotation();
        quotation.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, ActorId);

        quotation.Submit(ActorId);
        quotation.Status.Should().Be(QuotationStatus.Submitted);

        quotation.Approve(ActorId);
        quotation.Status.Should().Be(QuotationStatus.Approved);

        var salesOrderId = Guid.NewGuid();
        quotation.MarkConverted(salesOrderId, ActorId);
        quotation.Status.Should().Be(QuotationStatus.Converted);
        quotation.ConvertedSalesOrderId.Should().Be(salesOrderId);
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var quotation = CreateQuotation();
        quotation.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, ActorId);
        quotation.Submit(ActorId);

        var act = () => quotation.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "QUOTATION_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyConverted()
    {
        var quotation = CreateQuotation();
        quotation.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, ActorId);
        quotation.Submit(ActorId);
        quotation.Approve(ActorId);
        quotation.MarkConverted(Guid.NewGuid(), ActorId);

        var act = () => quotation.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "QUOTATION_INVALID_TRANSITION");
    }

    [Fact]
    public void ExpireIfPastDue_Should_Expire_When_PastExpiryDate()
    {
        var quotation = CreateQuotation(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));

        quotation.ExpireIfPastDue(new DateOnly(2026, 2, 1), ActorId);

        quotation.Status.Should().Be(QuotationStatus.Expired);
    }

    [Fact]
    public void ExpireIfPastDue_Should_NotExpire_When_NotYetDue()
    {
        var quotation = CreateQuotation(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));

        quotation.ExpireIfPastDue(new DateOnly(2026, 1, 15), ActorId);

        quotation.Status.Should().Be(QuotationStatus.Draft);
    }
}
