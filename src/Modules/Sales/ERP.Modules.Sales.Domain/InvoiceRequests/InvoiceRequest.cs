using ERP.Modules.Sales.Domain.InvoiceRequests.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.InvoiceRequests;

/// <summary>
/// Aggregate Root for Sales' request that Finance invoice a Shipped/Delivered Sales Order. This is
/// explicitly the source document Finance's future Accounts Receivable will consume (per the Chief
/// Architect roadmap review in PROGRESS.md) - Finance does not exist yet (Phase 7), so this aggregate's
/// lifecycle stops at Draft -> Submitted -> Approved/Rejected/Cancelled. No GL posting, no
/// invoice-numbering-that-implies-real-invoicing, and no payment step belong here.
/// </summary>
public sealed class InvoiceRequest : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<InvoiceRequestLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid SalesOrderId { get; private set; }

    public Guid ShipmentId { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid CurrencyId { get; private set; }

    public InvoiceRequestStatus Status { get; private set; }

    /// <summary>Set by AttachWorkflowInstance once Submit has started an approval instance in the
    /// Workflow module - lets InvoiceRequestWorkflowOutcomeHandler match this request against the
    /// Workflow module's ApprovalOutcomeAnnounced notification.</summary>
    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<InvoiceRequestLine> Lines => _lines.AsReadOnly();

    public decimal RequestedAmount => _lines.Sum(l => l.LineAmount);

    private InvoiceRequest()
    {
    }

    private InvoiceRequest(
        Guid id, Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid shipmentId, Guid customerId,
        Guid currencyId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SalesOrderId = salesOrderId;
        ShipmentId = shipmentId;
        CustomerId = customerId;
        CurrencyId = currencyId;
        Status = InvoiceRequestStatus.Draft;
        MarkCreated(createdBy);
    }

    public static InvoiceRequest Create(
        Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid shipmentId, Guid customerId,
        Guid currencyId, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("INVOICE_REQUEST_CODE_REQUIRED", "Invoice Request code is required.");
        }

        var invoiceRequest = new InvoiceRequest(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), salesOrderId, shipmentId, customerId,
            currencyId, createdBy);

        invoiceRequest.RaiseDomainEvent(new InvoiceRequestCreated(invoiceRequest.Id, tenantId, companyId, invoiceRequest.Code, salesOrderId, shipmentId));
        return invoiceRequest;
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module
    /// has accepted the approval request, so this request can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != InvoiceRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted invoice request.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    public void AddLine(Guid salesOrderLineId, Guid productId, decimal quantity, decimal unitPrice, Guid actorId)
    {
        EnsureEditable();
        _lines.Add(new InvoiceRequestLine(Id, salesOrderLineId, productId, quantity, unitPrice));
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_NO_LINES", "An Invoice Request requires at least one line.");
        }

        Status = InvoiceRequestStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InvoiceRequestSubmitted(Id));
    }

    /// <summary>Approve/Reject are never invoked directly from the API - they are applied by
    /// InvoiceRequestWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// request's WorkflowInstanceId (docs/specifications/workflows/ApprovalWorkflow.md: "Business
    /// modules... never implement approval state transitions themselves").</summary>
    public void Approve(Guid actorId)
    {
        if (Status != InvoiceRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_INVALID_TRANSITION", "Only a Submitted invoice request can be approved.");
        }

        Status = InvoiceRequestStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InvoiceRequestApproved(Id, RequestedAmount));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != InvoiceRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_INVALID_TRANSITION", "Only a Submitted invoice request can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("INVOICE_REQUEST_REJECT_REASON_REQUIRED", "A reason is required to reject an Invoice Request.");
        }

        Status = InvoiceRequestStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InvoiceRequestRejected(Id, reason.Trim()));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is InvoiceRequestStatus.Approved or InvoiceRequestStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_INVALID_TRANSITION", "An Approved or already Cancelled invoice request cannot be cancelled.");
        }

        Status = InvoiceRequestStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InvoiceRequestCancelled(Id));
    }

    private void EnsureEditable()
    {
        if (Status != InvoiceRequestStatus.Draft)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_NOT_EDITABLE", "Only a Draft Invoice Request can be edited.");
        }
    }
}
