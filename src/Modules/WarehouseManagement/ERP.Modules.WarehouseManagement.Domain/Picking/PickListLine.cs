using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.Picking;

/// <summary>
/// Owned child entity of PickList - one per Shipment Line (Business Rule 1/2, docs/specifications/usecases/
/// warehouse/Picking.md). Bin and Item/Quantity confirmation are two independent concerns that may each
/// arrive in their own call (a manual UI submission may supply both at once; an RF scan supplies exactly one
/// - Business Rule 9) - ConfirmBin/ConfirmItem are therefore separate methods, both orchestrated by
/// PickList.ConfirmLine, which is the single entry point both the manual and RF-scan paths share.
///
/// Product and Quantity are structurally enforced here (Business Rule 6): a Product mismatch or an
/// over-Requested Quantity is rejected outright, never partially applied. A Bin mismatch under Directed
/// Picking is not a rejection - it flags Exception instead (Business Rule 5), the one place a Confirm call
/// is accepted but does not advance picking progress. Lot/Batch/Serial are captured, not enforced - there is
/// no upstream expected value to compare against (Business Rule 6).
/// </summary>
public sealed class PickListLine : Entity<Guid>
{
    public Guid PickListId { get; private set; }

    public Guid ShipmentLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal RequestedQuantity { get; private set; }

    public decimal PickedQuantity { get; private set; }

    public Guid? SuggestedBinId { get; private set; }

    public bool IsDirected { get; private set; }

    public Guid WarehouseTaskId { get; private set; }

    public PickListLineStatus LineStatus { get; private set; }

    public Guid? ConfirmedBinId { get; private set; }

    public string? ConfirmedLotNumber { get; private set; }

    public string? ConfirmedBatchNumber { get; private set; }

    public string? ConfirmedSerialNumbers { get; private set; }

    public string? ShortPickReason { get; private set; }

    public string? ExceptionReason { get; private set; }

    /// <summary>Picked or ShortPicked - the only two Statuses Pick List Completion accepts (Business Rule 8).</summary>
    public bool IsTerminal => LineStatus is PickListLineStatus.Picked or PickListLineStatus.ShortPicked;

    private PickListLine()
    {
    }

    internal PickListLine(
        Guid pickListId, Guid shipmentLineId, Guid productId, decimal requestedQuantity, Guid? suggestedBinId,
        bool isDirected, Guid warehouseTaskId)
        : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("PICK_LIST_LINE_PRODUCT_REQUIRED", "A Product is required.");
        }

        if (requestedQuantity <= 0)
        {
            throw new DomainException("PICK_LIST_LINE_QUANTITY_INVALID", "Requested Quantity must be greater than zero.");
        }

        if (warehouseTaskId == Guid.Empty)
        {
            throw new DomainException("PICK_LIST_LINE_WAREHOUSE_TASK_REQUIRED", "A linked Warehouse Task is required.");
        }

        PickListId = pickListId;
        ShipmentLineId = shipmentLineId;
        ProductId = productId;
        RequestedQuantity = requestedQuantity;
        PickedQuantity = 0;
        SuggestedBinId = suggestedBinId;
        IsDirected = isDirected;
        WarehouseTaskId = warehouseTaskId;
        LineStatus = PickListLineStatus.Pending;
    }

    /// <summary>isMismatch is pre-computed by the Application layer (found-by-Code Bin lookup via
    /// IBinRepository, then compared against SuggestedBinId - Business Rule 5) - this entity only records
    /// the already-computed outcome, mirroring PutAwayTask.RecordBinConfirmation's identical split. Returns
    /// false when the confirmation was flagged as an Exception instead of applied.</summary>
    internal bool ConfirmBin(Guid confirmedBinId, bool isMismatch)
    {
        EnsureConfirmable();

        if (isMismatch)
        {
            FlagException("PICK_BIN_MISMATCH");
            return false;
        }

        ConfirmedBinId = confirmedBinId;
        return true;
    }

    /// <summary>Product is always validated against this Line's own ProductId (hard rejection, never
    /// partially applied); Quantity accumulates across calls and may never exceed RequestedQuantity (also a
    /// hard rejection); Lot/Batch/Serial are recorded as fact, last-scan-wins (Business Rule 6).</summary>
    internal void ConfirmItem(Guid confirmedProductId, decimal quantity, string? lotNumber, string? batchNumber, string? serialNumbers)
    {
        EnsureConfirmable();

        if (confirmedProductId != ProductId)
        {
            throw new BusinessRuleViolationException("PICK_PRODUCT_MISMATCH", "The scanned/typed Product does not match this Line's own Product.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("PICK_LIST_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (PickedQuantity + quantity > RequestedQuantity)
        {
            throw new BusinessRuleViolationException("PICK_QUANTITY_EXCEEDS_REQUESTED", "The confirmed Quantity would exceed the Requested Quantity.");
        }

        ConfirmedLotNumber = lotNumber;
        ConfirmedBatchNumber = batchNumber;
        ConfirmedSerialNumbers = serialNumbers;
        PickedQuantity += quantity;
        LineStatus = PickedQuantity == RequestedQuantity ? PickListLineStatus.Picked : PickListLineStatus.InProgress;
    }

    /// <summary>The only way a Line reaches a terminal state without fulfilling its full RequestedQuantity
    /// (Business Rule 4). Available from Pending, InProgress, or Exception - freezes whatever PickedQuantity
    /// has already been reached, including zero.</summary>
    internal void ShortPick(string shortPickReason)
    {
        if (IsTerminal)
        {
            throw new BusinessRuleViolationException("PICK_LIST_LINE_NOT_SHORT_PICKABLE", "A Line already Picked or Short Picked cannot be Short Picked again.");
        }

        if (string.IsNullOrWhiteSpace(shortPickReason))
        {
            throw new DomainException("PICK_LIST_LINE_SHORT_PICK_REASON_REQUIRED", "A Short Pick reason is required.");
        }

        ShortPickReason = shortPickReason.Trim();
        LineStatus = PickListLineStatus.ShortPicked;
    }

    /// <summary>A staff-reported blocking issue, distinct from the system-detected Bin mismatch ConfirmBin
    /// itself flags (Business Rule 7a).</summary>
    internal void ReportException(string exceptionReason)
    {
        if (LineStatus is not (PickListLineStatus.Pending or PickListLineStatus.InProgress))
        {
            throw new BusinessRuleViolationException("PICK_LIST_LINE_NOT_REPORTABLE", "Only a Pending or InProgress Line can have an Exception reported.");
        }

        if (string.IsNullOrWhiteSpace(exceptionReason))
        {
            throw new DomainException("PICK_LIST_LINE_EXCEPTION_REASON_REQUIRED", "An Exception reason is required.");
        }

        FlagException(exceptionReason.Trim());
    }

    /// <summary>Discards any partial confirmation and returns to Pending, not InProgress, even if
    /// PickedQuantity > 0 already - the already-banked PickedQuantity from prior successful confirmations is
    /// deliberately retained underneath (Business Rule 7, a documented divergence from Put-away's own
    /// Business Rule 6, which resets the whole confirmation pair).</summary>
    internal void ResolveException()
    {
        if (LineStatus != PickListLineStatus.Exception)
        {
            throw new BusinessRuleViolationException("PICK_LIST_LINE_NOT_IN_EXCEPTION", "Only a Line in Exception can be resolved.");
        }

        ConfirmedBinId = null;
        ConfirmedLotNumber = null;
        ConfirmedBatchNumber = null;
        ConfirmedSerialNumbers = null;
        ExceptionReason = null;
        LineStatus = PickListLineStatus.Pending;
    }

    private void FlagException(string reason)
    {
        LineStatus = PickListLineStatus.Exception;
        ExceptionReason = reason;
    }

    private void EnsureConfirmable()
    {
        if (LineStatus is not (PickListLineStatus.Pending or PickListLineStatus.InProgress))
        {
            throw new BusinessRuleViolationException("PICK_LIST_LINE_NOT_CONFIRMABLE", "Only a Pending or InProgress Line can record a confirmation.");
        }
    }
}
