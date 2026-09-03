using ERP.Modules.Sales.Domain.InvoiceRequests;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using InvoiceRequestAggregate = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class InvoiceRequestTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SalesOrderId = Guid.NewGuid();
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();

    private static InvoiceRequestAggregate CreateInvoiceRequest() =>
        InvoiceRequestAggregate.Create(TenantId, CompanyId, "inv-req-001", SalesOrderId, ShipmentId, CustomerId, CurrencyId, ActorId);

    [Fact]
    public void Create_Should_CreateDraftInvoiceRequest()
    {
        var invoiceRequest = CreateInvoiceRequest();

        invoiceRequest.Code.Should().Be("INV-REQ-001");
        invoiceRequest.Status.Should().Be(InvoiceRequestStatus.Draft);
        invoiceRequest.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "InvoiceRequestCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => InvoiceRequestAggregate.Create(TenantId, CompanyId, " ", SalesOrderId, ShipmentId, CustomerId, CurrencyId, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_CODE_REQUIRED");
    }

    [Fact]
    public void AddLine_Should_ComputeLineAmount()
    {
        var invoiceRequest = CreateInvoiceRequest();

        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 3m, 50m, ActorId);

        invoiceRequest.Lines.Single().LineAmount.Should().Be(150m);
        invoiceRequest.RequestedAmount.Should().Be(150m);
    }

    [Fact]
    public void AddLine_Should_Throw_When_QuantityInvalid()
    {
        var invoiceRequest = CreateInvoiceRequest();

        var act = () => invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 0m, 50m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_LINE_QUANTITY_INVALID");
    }

    [Fact]
    public void Submit_Should_Throw_When_NoLines()
    {
        var invoiceRequest = CreateInvoiceRequest();

        var act = () => invoiceRequest.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_NO_LINES");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughApproval()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);

        invoiceRequest.Submit(ActorId);
        invoiceRequest.Status.Should().Be(InvoiceRequestStatus.Submitted);

        invoiceRequest.Approve(ActorId);
        invoiceRequest.Status.Should().Be(InvoiceRequestStatus.Approved);
        invoiceRequest.DomainEvents.Should().Contain(e => e.GetType().Name == "InvoiceRequestApproved");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);
        invoiceRequest.Submit(ActorId);

        var act = () => invoiceRequest.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_Succeed_When_Submitted()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);
        invoiceRequest.Submit(ActorId);

        invoiceRequest.Reject("Amount mismatch", ActorId);

        invoiceRequest.Status.Should().Be(InvoiceRequestStatus.Rejected);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotSubmitted()
    {
        var invoiceRequest = CreateInvoiceRequest();

        var act = () => invoiceRequest.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyApproved()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);
        invoiceRequest.Submit(ActorId);
        invoiceRequest.Approve(ActorId);

        var act = () => invoiceRequest.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Succeed_FromDraft()
    {
        var invoiceRequest = CreateInvoiceRequest();

        invoiceRequest.Cancel(ActorId);

        invoiceRequest.Status.Should().Be(InvoiceRequestStatus.Cancelled);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Succeed_WhenSubmitted()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);
        invoiceRequest.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        invoiceRequest.AttachWorkflowInstance(workflowInstanceId, ActorId);

        invoiceRequest.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var invoiceRequest = CreateInvoiceRequest();

        var act = () => invoiceRequest.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_INVALID_TRANSITION");
    }

    [Fact]
    public void AddLine_Should_Throw_When_NotDraft()
    {
        var invoiceRequest = CreateInvoiceRequest();
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);
        invoiceRequest.Submit(ActorId);

        var act = () => invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "INVOICE_REQUEST_NOT_EDITABLE");
    }
}
