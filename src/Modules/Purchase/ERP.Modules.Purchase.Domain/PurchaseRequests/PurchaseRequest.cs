using ERP.Modules.Purchase.Domain.PurchaseRequests.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseRequests;

/// <summary>
/// Aggregate Root. The procurement-side mirror of Sales' Quotation: a document that is created, submitted
/// for approval, and either approved or rejected - no reservation/financial side effects yet (that begins
/// with RFQ/Purchase Order, out of scope this pass). Follows Quotation's exact reference shape (private
/// ctor + Create() factory, enum Status with explicit transitions, owned child collection, one DomainEvent
/// per transition). No formal specification file exists for Purchase Request - business rules are inferred
/// from the user's explicit requirement list and Quotation's own precedent, documented in the module README.
/// </summary>
public sealed class PurchaseRequest : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<PurchaseRequestLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid DepartmentId { get; private set; }

    public Guid RequestedBy { get; private set; }

    public string RequestedByName { get; private set; } = null!;

    public PurchaseRequestPriority Priority { get; private set; }

    public DateOnly RequiredDate { get; private set; }

    /// <summary>Free-form - no Cost Center master-data module exists yet (docs/product/MODULES.md lists it as not-yet-built), so no FK/HTTP validation is possible.</summary>
    public string? CostCenter { get; private set; }

    /// <summary>Free-form - no Budget module exists yet (docs/product/MODULES.md lists Budget under Finance/Project, neither built), same reasoning as CostCenter.</summary>
    public string? BudgetReference { get; private set; }

    public string? Remark { get; private set; }

    public PurchaseRequestStatus Status { get; private set; }

    /// <summary>Set by AttachWorkflowInstance once Submit has started an approval instance in the
    /// Workflow module. Used to correlate an incoming ApprovalOutcomeAnnounced notification back to this
    /// Purchase Request - see the module README's "Workflow integration" section.</summary>
    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<PurchaseRequestLine> Lines => _lines.AsReadOnly();

    private PurchaseRequest()
    {
    }

    private PurchaseRequest(
        Guid id, Guid tenantId, Guid companyId, string code, Guid departmentId, Guid requestedBy,
        string requestedByName, PurchaseRequestPriority priority, DateOnly requiredDate, string? costCenter,
        string? budgetReference, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        DepartmentId = departmentId;
        RequestedBy = requestedBy;
        RequestedByName = requestedByName;
        Priority = priority;
        RequiredDate = requiredDate;
        CostCenter = costCenter;
        BudgetReference = budgetReference;
        Remark = remark;
        Status = PurchaseRequestStatus.Draft;
        MarkCreated(createdBy);
    }

    public static PurchaseRequest Create(
        Guid tenantId, Guid companyId, string code, Guid departmentId, Guid requestedBy, string requestedByName,
        PurchaseRequestPriority priority, DateOnly requiredDate, DateOnly asOf, string? costCenter,
        string? budgetReference, string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PURCHASE_REQUEST_CODE_REQUIRED", "Purchase Request code is required.");
        }

        if (departmentId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_REQUEST_DEPARTMENT_REQUIRED", "A Purchase Request must belong to a Department.");
        }

        if (requiredDate < asOf)
        {
            throw new DomainException("PURCHASE_REQUEST_REQUIRED_DATE_PAST", "Required date cannot be in the past.");
        }

        var request = new PurchaseRequest(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), departmentId, requestedBy,
            requestedByName, priority, requiredDate, costCenter?.Trim(), budgetReference?.Trim(), remark?.Trim(), createdBy);

        request.RaiseDomainEvent(new PurchaseRequestCreated(request.Id, tenantId, companyId, request.Code, departmentId, requestedByName));
        return request;
    }

    public void AddLine(Guid productId, string? description, decimal quantity, Guid warehouseId, string? remark, Guid actorId)
    {
        EnsureEditable();

        if (_lines.Any(l => l.ProductId == productId))
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_PRODUCT_DUPLICATE", "Products cannot repeat on a Purchase Request.");
        }

        _lines.Add(new PurchaseRequestLine(Id, productId, description, quantity, warehouseId, remark));
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_NO_LINES", "A Purchase Request requires at least one line to be submitted.");
        }

        Status = PurchaseRequestStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseRequestSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request, so this Purchase Request can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != PurchaseRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted purchase request.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Approve/Reject are never invoked directly from the API - they are applied by
    /// PurchaseRequestWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// Purchase Request's WorkflowInstanceId (business modules never implement approval state transitions
    /// themselves). The methods remain public on the aggregate because that handler lives in the
    /// Application layer, not inside this class.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != PurchaseRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_INVALID_TRANSITION", "Only a Submitted purchase request can be approved.");
        }

        Status = PurchaseRequestStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseRequestApproved(Id, TenantId, RequestedByName));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != PurchaseRequestStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_INVALID_TRANSITION", "Only a Submitted purchase request can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("PURCHASE_REQUEST_REJECT_REASON_REQUIRED", "A reason is required to reject a purchase request.");
        }

        Status = PurchaseRequestStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseRequestRejected(Id, TenantId, RequestedByName, reason.Trim()));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is PurchaseRequestStatus.Rejected or PurchaseRequestStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_INVALID_TRANSITION", "A Rejected or already Cancelled purchase request cannot be cancelled.");
        }

        Status = PurchaseRequestStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseRequestCancelled(Id));
    }

    private void EnsureEditable()
    {
        if (Status != PurchaseRequestStatus.Draft)
        {
            throw new BusinessRuleViolationException("PURCHASE_REQUEST_NOT_EDITABLE", "Only a Draft purchase request can be edited.");
        }
    }
}
