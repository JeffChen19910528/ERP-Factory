using ERP.Modules.Inventory.Domain.StockTransfers.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.StockTransfers;

/// <summary>
/// Aggregate Root. A request to move one or more Product/Lot balances from one Warehouse to another - the
/// third Inventory-owned document to reuse IInventoryPostingService, alongside Cycle Count's own
/// "Adjustment Proposal" and the standalone Stock Adjustment feature (see
/// docs/specifications/usecases/inventory/StockTransfer.md). Mirrors StockAdjustment's own shape exactly
/// (private ctor + Create() factory, one DomainEvent per transition, lines populated once at Create,
/// Approved and Completed deliberately separate, no per-line "counted" gate).
///
/// "No direct StockItem modification. No direct Inventory table access." is enforced structurally: this
/// aggregate has no knowledge of StockItem at all. Complete() only transitions this aggregate's own Status -
/// the Application layer's CompleteStockTransferCommandHandler is the one place that reads this request's
/// Lines and calls IInventoryPostingService.PostIssueAsync (at SourceWarehouseId) then
/// IInventoryPostingService.PostReceiptAsync (at DestinationWarehouseId) per line, exactly mirroring how
/// CompleteStockAdjustmentCommandHandler/CompleteCycleCountPlanCommandHandler orchestrate posting outside
/// their own aggregates.
/// </summary>
public sealed class StockTransfer : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<StockTransferLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid SourceWarehouseId { get; private set; }

    public Guid DestinationWarehouseId { get; private set; }

    public string TransferReason { get; private set; } = null!;

    public DateOnly TransferDate { get; private set; }

    public Guid RequestedBy { get; private set; }

    public string RequestedByName { get; private set; } = null!;

    public string? Remark { get; private set; }

    public StockTransferStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<StockTransferLine> Lines => _lines.AsReadOnly();

    private StockTransfer()
    {
    }

    private StockTransfer(
        Guid id, Guid tenantId, Guid companyId, string code, Guid sourceWarehouseId, Guid destinationWarehouseId,
        string transferReason, DateOnly transferDate, Guid requestedBy, string requestedByName, string? remark,
        Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SourceWarehouseId = sourceWarehouseId;
        DestinationWarehouseId = destinationWarehouseId;
        TransferReason = transferReason;
        TransferDate = transferDate;
        RequestedBy = requestedBy;
        RequestedByName = requestedByName;
        Remark = remark;
        Status = StockTransferStatus.Draft;
        MarkCreated(createdBy);
    }

    public static StockTransfer Create(
        Guid tenantId, Guid companyId, string code, Guid sourceWarehouseId, Guid destinationWarehouseId,
        string transferReason, DateOnly transferDate, Guid requestedBy, string requestedByName, string? remark,
        IReadOnlyCollection<StockTransferLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("STOCK_TRANSFER_CODE_REQUIRED", "Stock Transfer code is required.");
        }

        if (string.IsNullOrWhiteSpace(transferReason))
        {
            throw new DomainException("STOCK_TRANSFER_REASON_REQUIRED", "A Transfer Reason is required.");
        }

        if (sourceWarehouseId == Guid.Empty || destinationWarehouseId == Guid.Empty)
        {
            throw new DomainException("STOCK_TRANSFER_WAREHOUSE_REQUIRED", "Both a Source and Destination Warehouse are required.");
        }

        if (sourceWarehouseId == destinationWarehouseId)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_SAME_WAREHOUSE", "Source and Destination Warehouse must differ.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_NO_LINES", "A Stock Transfer requires at least one line.");
        }

        var transfer = new StockTransfer(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), sourceWarehouseId, destinationWarehouseId,
            transferReason.Trim(), transferDate, requestedBy, requestedByName, remark?.Trim(), createdBy);

        foreach (var line in lines)
        {
            transfer._lines.Add(new StockTransferLine(
                transfer.Id, line.ProductId, line.LotNumber, line.BatchNumber, line.SourceZoneCode, line.DestinationZoneCode,
                line.Quantity, line.Remark));
        }

        transfer.RaiseDomainEvent(new StockTransferCreated(transfer.Id, tenantId, companyId, transfer.Code));

        return transfer;
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = StockTransferStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockTransferSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != StockTransferStatus.Submitted)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Stock Transfer.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Never invoked directly from the API - applied only by StockTransferWorkflowOutcomeHandler
    /// on a final Approved outcome. Never touches Inventory - purely the authorization decision. Physical
    /// execution (posting Issue+Receipt) is the distinct, later Complete() action.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != StockTransferStatus.Submitted)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_INVALID_TRANSITION", "Only a Submitted Stock Transfer can be approved.");
        }

        Status = StockTransferStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockTransferApproved(Id));
    }

    /// <summary>Called only by CompleteStockTransferCommandHandler, and only after every line's Issue and
    /// Receipt have already been successfully posted to Inventory (Application layer orchestration - this
    /// aggregate has no knowledge of Inventory at all).</summary>
    public void Complete(Guid actorId)
    {
        if (Status != StockTransferStatus.Approved)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_INVALID_TRANSITION", "Only an Approved Stock Transfer can be completed.");
        }

        Status = StockTransferStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockTransferCompleted(Id, TenantId, RequestedBy));
    }

    /// <summary>Available from Draft, Submitted, or Approved - never once Completed, since stock has
    /// already moved at that point (mirrors StockAdjustment/CycleCountPlan/PurchaseReturn's own
    /// Cancel-through-Approved reasoning).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (StockTransferStatus.Draft or StockTransferStatus.Submitted or StockTransferStatus.Approved))
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_INVALID_TRANSITION", "Only a Draft, Submitted, or Approved Stock Transfer can be cancelled.");
        }

        Status = StockTransferStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new StockTransferCancelled(Id, TenantId, RequestedBy));
    }

    private void EnsureDraft()
    {
        if (Status != StockTransferStatus.Draft)
        {
            throw new BusinessRuleViolationException("STOCK_TRANSFER_NOT_EDITABLE", "Only a Draft Stock Transfer can be edited.");
        }
    }
}
