using ERP.Modules.Inventory.Domain.StockAdjustments.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.StockAdjustments;

/// <summary>
/// Aggregate Root. A standalone, ad-hoc request to correct one or more Product/Warehouse/Lot on-hand
/// balances - the general-purpose counterpart to Cycle Count's own narrower "Adjustment Proposal" (see
/// docs/specifications/usecases/inventory/StockAdjustment.md). Mirrors CycleCountPlan's own shape exactly
/// (private ctor + Create() factory, one DomainEvent per transition, lines populated once at Create,
/// Approved and Completed deliberately separate) but has no per-line "counted" gate - every line is already
/// fully specified at Create time, so Submit is available directly from Draft.
///
/// "No direct modification of stock balances" is enforced structurally: this aggregate has no knowledge of
/// StockItem at all. Complete() only transitions this aggregate's own Status - the Application layer's
/// CompleteStockAdjustmentCommandHandler is the one place that reads this request's Lines and calls
/// IInventoryPostingService.PostAdjustmentAsync per line, exactly mirroring
/// CompleteCycleCountPlanCommandHandler's own orchestration outside the aggregate itself.
/// </summary>
public sealed class StockAdjustment : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<StockAdjustmentLine> _lines = [];

    public string Code { get; private set; } = null!;

    public string Reason { get; private set; } = null!;

    public string? ReferenceDocumentType { get; private set; }

    public Guid? ReferenceDocumentId { get; private set; }

    public Guid RequestedBy { get; private set; }

    public string RequestedByName { get; private set; } = null!;

    public string? Remark { get; private set; }

    public StockAdjustmentStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<StockAdjustmentLine> Lines => _lines.AsReadOnly();

    private StockAdjustment()
    {
    }

    private StockAdjustment(
        Guid id, Guid tenantId, Guid companyId, string code, string reason, string? referenceDocumentType,
        Guid? referenceDocumentId, Guid requestedBy, string requestedByName, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Reason = reason;
        ReferenceDocumentType = referenceDocumentType;
        ReferenceDocumentId = referenceDocumentId;
        RequestedBy = requestedBy;
        RequestedByName = requestedByName;
        Remark = remark;
        Status = StockAdjustmentStatus.Draft;
        MarkCreated(createdBy);
    }

    public static StockAdjustment Create(
        Guid tenantId, Guid companyId, string code, string reason, string? referenceDocumentType,
        Guid? referenceDocumentId, Guid requestedBy, string requestedByName, string? remark,
        IReadOnlyCollection<StockAdjustmentLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("STOCK_ADJUSTMENT_CODE_REQUIRED", "Stock Adjustment code is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("STOCK_ADJUSTMENT_REASON_REQUIRED", "An Adjustment Reason is required.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_NO_LINES", "A Stock Adjustment requires at least one line.");
        }

        var adjustment = new StockAdjustment(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), reason.Trim(), referenceDocumentType?.Trim(),
            referenceDocumentId, requestedBy, requestedByName, remark?.Trim(), createdBy);

        foreach (var line in lines)
        {
            adjustment._lines.Add(new StockAdjustmentLine(
                adjustment.Id, line.ProductId, line.WarehouseId, line.LotNumber, line.BatchNumber, line.Direction,
                line.Quantity, line.Remark));
        }

        adjustment.RaiseDomainEvent(new StockAdjustmentCreated(adjustment.Id, tenantId, companyId, adjustment.Code));

        return adjustment;
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = StockAdjustmentStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockAdjustmentSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != StockAdjustmentStatus.Submitted)
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Stock Adjustment.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Never invoked directly from the API - applied only by StockAdjustmentWorkflowOutcomeHandler
    /// on a final Approved outcome. Never touches Inventory - purely the authorization decision. Physical
    /// execution (posting Inventory Adjustments) is the distinct, later Complete() action.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != StockAdjustmentStatus.Submitted)
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_INVALID_TRANSITION", "Only a Submitted Stock Adjustment can be approved.");
        }

        Status = StockAdjustmentStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockAdjustmentApproved(Id));
    }

    /// <summary>Called only by CompleteStockAdjustmentCommandHandler, and only after every line has already
    /// been successfully posted to Inventory as an Adjustment (Application layer orchestration - this
    /// aggregate has no knowledge of Inventory at all).</summary>
    public void Complete(Guid actorId)
    {
        if (Status != StockAdjustmentStatus.Approved)
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_INVALID_TRANSITION", "Only an Approved Stock Adjustment can be completed.");
        }

        Status = StockAdjustmentStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockAdjustmentCompleted(Id, TenantId, RequestedBy));
    }

    /// <summary>Available from Draft, Submitted, or Approved - never once Completed, since stock has
    /// already been adjusted at that point (mirrors CycleCountPlan/PurchaseReturn's own Cancel-through-
    /// Approved reasoning).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (StockAdjustmentStatus.Draft or StockAdjustmentStatus.Submitted or StockAdjustmentStatus.Approved))
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_INVALID_TRANSITION", "Only a Draft, Submitted, or Approved Stock Adjustment can be cancelled.");
        }

        Status = StockAdjustmentStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockAdjustmentCancelled(Id, TenantId, RequestedBy));
    }

    private void EnsureDraft()
    {
        if (Status != StockAdjustmentStatus.Draft)
        {
            throw new BusinessRuleViolationException("STOCK_ADJUSTMENT_NOT_EDITABLE", "Only a Draft Stock Adjustment can be edited.");
        }
    }
}
