using ERP.Modules.WarehouseManagement.Domain.Picking.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.Picking;

/// <summary>
/// Aggregate Root. Header-and-lines document sourced from a Sales Shipment - one Shipment maps to one
/// PickList, one ShipmentLine maps to one PickListLine (Business Rule 1/2, docs/specifications/usecases/
/// warehouse/Picking.md). Same shape discipline as GoodsReceipt/GoodsReceiptLine (Purchase) - the first
/// Warehouse Management aggregate to use an owned-child-collection shape rather than Bin/WarehouseTask/
/// PutAwayTask's flat shape.
///
/// Each PickListLine, at Create time, spawns exactly one linked WarehouseTask (TaskType = Picking) - the
/// Application layer creates that WarehouseTask and passes its Id in via PickListLineInput.WarehouseTaskId
/// before this aggregate is ever constructed (mirrors PutAwayTask's own "WarehouseTask is the generic
/// execution record, this aggregate is the business-feature-specific companion state" split, just inverted:
/// here PickList is the aggregate root and WarehouseTask is the child reference).
/// </summary>
public sealed class PickList : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<PickListLine> _lines = [];

    public Guid ShipmentId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public PickingStrategy PickingStrategy { get; private set; }

    public PickListStatus Status { get; private set; }

    public string? Remark { get; private set; }

    public IReadOnlyCollection<PickListLine> Lines => _lines.AsReadOnly();

    private PickList()
    {
    }

    private PickList(
        Guid id, Guid tenantId, Guid companyId, Guid shipmentId, Guid warehouseId, PickingStrategy pickingStrategy,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ShipmentId = shipmentId;
        WarehouseId = warehouseId;
        PickingStrategy = pickingStrategy;
        Status = PickListStatus.Pending;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static PickList Create(
        Guid tenantId, Guid companyId, Guid shipmentId, Guid warehouseId, PickingStrategy pickingStrategy, string? remark,
        IReadOnlyCollection<PickListLineInput> lines, Guid createdBy)
    {
        if (shipmentId == Guid.Empty)
        {
            throw new DomainException("PICK_LIST_SHIPMENT_REQUIRED", "A source Shipment is required.");
        }

        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("PICK_LIST_WAREHOUSE_REQUIRED", "A Warehouse is required.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("PICK_LIST_NO_LINES", "A Pick List requires at least one Line.");
        }

        var pickList = new PickList(Guid.NewGuid(), tenantId, companyId, shipmentId, warehouseId, pickingStrategy, remark?.Trim(), createdBy);

        foreach (var line in lines)
        {
            pickList._lines.Add(new PickListLine(
                pickList.Id, line.ShipmentLineId, line.ProductId, line.RequestedQuantity, line.SuggestedBinId, line.IsDirected,
                line.WarehouseTaskId));
        }

        pickList.RaiseDomainEvent(new PickListCreated(pickList.Id, tenantId, companyId, shipmentId, warehouseId));

        return pickList;
    }

    /// <summary>
    /// Single entry point both a manual UI submission and an RF-scan re-dispatch share (Business Rule 9) -
    /// confirmedBinId/confirmedProductId are each independently optional so a Bin-only scan and an Item-only
    /// scan can each call this without supplying the other; a manual submission typically supplies both at
    /// once. If the Bin confirmation flags an Exception, the Item confirmation (if also supplied this same
    /// call) is not attempted - a mismatched Bin is a hard stop for this call, not a partial application.
    /// </summary>
    public void ConfirmLine(
        Guid lineId, Guid? confirmedBinId, bool binMismatch, Guid? confirmedProductId, decimal? quantity, string? lotNumber,
        string? batchNumber, string? serialNumbers, Guid actorId)
    {
        var line = GetLineOrThrow(lineId);
        var flaggedException = false;

        if (confirmedBinId.HasValue)
        {
            flaggedException = !line.ConfirmBin(confirmedBinId.Value, binMismatch);
        }

        if (!flaggedException && confirmedProductId.HasValue)
        {
            line.ConfirmItem(confirmedProductId.Value, quantity ?? 0, lotNumber, batchNumber, serialNumbers);
        }

        TryStart();
        MarkUpdated(actorId);

        RaiseDomainEvent(
            flaggedException
                ? new PickListLineExceptionFlagged(Id, line.Id, line.ExceptionReason!)
                : new PickListLineConfirmed(Id, line.Id, line.PickedQuantity, line.LineStatus.ToString()));
    }

    public void ShortPickLine(Guid lineId, string shortPickReason, Guid actorId)
    {
        var line = GetLineOrThrow(lineId);
        line.ShortPick(shortPickReason);

        TryStart();
        MarkUpdated(actorId);
        RaiseDomainEvent(new PickListLineShortPicked(Id, line.Id, line.ShortPickReason!));
    }

    public void ReportExceptionOnLine(Guid lineId, string exceptionReason, Guid actorId)
    {
        var line = GetLineOrThrow(lineId);
        line.ReportException(exceptionReason);

        TryStart();
        MarkUpdated(actorId);
        RaiseDomainEvent(new PickListLineExceptionFlagged(Id, line.Id, line.ExceptionReason!));
    }

    public void ResolveLineException(Guid lineId, Guid actorId)
    {
        var line = GetLineOrThrow(lineId);
        line.ResolveException();

        MarkUpdated(actorId);
        RaiseDomainEvent(new PickListLineExceptionResolved(Id, line.Id));
    }

    /// <summary>Requires every Line already Picked or ShortPicked (Business Rule 8) - the Application layer
    /// calls this before completing each linked WarehouseTask and before calling
    /// IShipmentPickingService.ConfirmPickingAsync, all in the same handler.</summary>
    public void Complete(Guid actorId)
    {
        EnsureNotTerminal();

        if (_lines.Any(l => !l.IsTerminal))
        {
            throw new BusinessRuleViolationException(
                "PICK_LIST_HAS_INCOMPLETE_LINES", "Every Line must be Picked or Short Picked before the Pick List can be completed.");
        }

        Status = PickListStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PickListCompleted(Id, ShipmentId));
    }

    /// <summary>Only while Status == Pending - once any Line has recorded a confirmation/Exception/Short
    /// Pick, the header has already left Pending (TryStart), narrowing this window structurally (Business
    /// Rule 11).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status != PickListStatus.Pending)
        {
            throw new BusinessRuleViolationException(
                "PICK_LIST_CANNOT_CANCEL", "Only a Pending Pick List, with no Line yet confirmed or started, can be cancelled.");
        }

        Status = PickListStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PickListCancelled(Id));
    }

    private void TryStart()
    {
        if (Status == PickListStatus.Pending)
        {
            Status = PickListStatus.InProgress;
            RaiseDomainEvent(new PickListStarted(Id));
        }
    }

    private void EnsureNotTerminal()
    {
        if (Status is PickListStatus.Completed or PickListStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("PICK_LIST_INVALID_TRANSITION", "A Completed or Cancelled Pick List can no longer be modified.");
        }
    }

    private PickListLine GetLineOrThrow(Guid lineId) =>
        _lines.FirstOrDefault(l => l.Id == lineId) ?? throw new EntityNotFoundException("PickListLine", lineId);
}
