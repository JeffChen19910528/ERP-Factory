using ERP.Modules.Sales.Domain.SalesReturns.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.SalesReturns;

/// <summary>
/// Aggregate Root for customer returns against a previously placed SalesOrder. Approval here only
/// records Sales' own decision to accept the return; it does not perform inspection or issue a credit
/// note - those steps belong to Finance per sales-domain-knowledge.md's Return Strategy and are out of
/// scope until that module exists. Approval now closes the "Inventory Return" gap: once Inventory
/// (which did not exist when this aggregate was first built) sees this return approved, it receives
/// the returned goods back into stock - see SalesReturnApprovedInventoryReturnHandler.
/// </summary>
public sealed class SalesReturn : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SalesReturnLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid SalesOrderId { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public DateOnly ReturnDate { get; private set; }

    public string? Reason { get; private set; }

    public SalesReturnStatus Status { get; private set; }

    /// <summary>Set by AttachWorkflowInstance once Submit has started an approval instance in the
    /// Workflow module - lets SalesReturnWorkflowOutcomeHandler match this return against the
    /// Workflow module's ApprovalOutcomeAnnounced notification.</summary>
    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<SalesReturnLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.LineTotal);

    private SalesReturn()
    {
    }

    private SalesReturn(
        Guid id, Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid customerId, Guid warehouseId,
        DateOnly returnDate, string? reason, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SalesOrderId = salesOrderId;
        CustomerId = customerId;
        WarehouseId = warehouseId;
        ReturnDate = returnDate;
        Reason = reason;
        Status = SalesReturnStatus.Draft;
        MarkCreated(createdBy);
    }

    public static SalesReturn Create(
        Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid customerId, Guid warehouseId,
        DateOnly returnDate, string? reason, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SALES_RETURN_CODE_REQUIRED", "Sales Return code is required.");
        }

        var salesReturn = new SalesReturn(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), salesOrderId, customerId, warehouseId,
            returnDate, reason?.Trim(), createdBy);

        salesReturn.RaiseDomainEvent(new SalesReturnCreated(salesReturn.Id, tenantId, companyId, salesReturn.Code, salesOrderId));
        return salesReturn;
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module
    /// has accepted the approval request, so this return can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != SalesReturnStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted return.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    public void AddLine(Guid salesOrderLineId, Guid productId, decimal quantity, decimal unitPrice, string? lineReason, Guid actorId)
    {
        EnsureEditable();
        _lines.Add(new SalesReturnLine(Id, salesOrderLineId, productId, quantity, unitPrice, lineReason));
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_NO_LINES", "A Sales Return requires at least one line.");
        }

        Status = SalesReturnStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesReturnSubmitted(Id));
    }

    /// <summary>Approve/Reject are no longer invoked directly from the API - they are applied by
    /// SalesReturnWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// return's WorkflowInstanceId (docs/specifications/workflows/ApprovalWorkflow.md: "Business
    /// modules... never implement approval state transitions themselves").</summary>
    public void Approve(Guid actorId)
    {
        if (Status != SalesReturnStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_INVALID_TRANSITION", "Only a Submitted return can be approved.");
        }

        Status = SalesReturnStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesReturnApproved(Id, TotalAmount));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != SalesReturnStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_INVALID_TRANSITION", "Only a Submitted return can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SALES_RETURN_REJECT_REASON_REQUIRED", "A reason is required to reject a Sales Return.");
        }

        Status = SalesReturnStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesReturnRejected(Id, reason.Trim()));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is SalesReturnStatus.Approved or SalesReturnStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_INVALID_TRANSITION", "An Approved or already Cancelled return cannot be cancelled.");
        }

        Status = SalesReturnStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesReturnCancelled(Id));
    }

    private void EnsureEditable()
    {
        if (Status != SalesReturnStatus.Draft)
        {
            throw new BusinessRuleViolationException("SALES_RETURN_NOT_EDITABLE", "Only a Draft Sales Return can be edited.");
        }
    }
}
