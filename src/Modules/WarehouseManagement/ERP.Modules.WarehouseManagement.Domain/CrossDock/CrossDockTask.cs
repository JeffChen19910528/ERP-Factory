using ERP.Modules.WarehouseManagement.Domain.CrossDock.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.CrossDock;

/// <summary>
/// Aggregate Root. A thin companion to an existing WarehouseTask (Business Rule 1, docs/specifications/
/// usecases/warehouse/CrossDock.md) - the exact same split Put-away already established: WarehouseTask
/// remains the canonical "what/where/qty" execution record; CrossDockTask owns only what is specific to
/// cross-docking - the three-way confirmation (Source Bin, Item, Destination Bin - one more fact than
/// Put-away's own Bin+Item pair, since a cross dock move has two physical endpoints), Exception handling,
/// and the two traceability references (SourceReferenceType/Id, DemandReferenceType/Id). Both Bins are
/// always Directed (assigned explicitly at Create) - there is no "Manual cross dock", so unlike PutAwayTask
/// there is no IsDirected field at all (Business Rule 5). Comparisons against the linked WarehouseTask's own
/// expected values (Product/Lot/Batch/Serial) happen at the Application layer, which has both records
/// loaded - this aggregate only records the already-computed match/mismatch outcome, mirroring
/// PutAwayTask's identical split.
/// </summary>
public sealed class CrossDockTask : CompanyOwnedAggregateRoot<Guid>
{
    public Guid WarehouseTaskId { get; private set; }

    public Guid SourceBinId { get; private set; }

    public Guid DestinationBinId { get; private set; }

    public CrossDockTaskStatus Status { get; private set; }

    public bool IsSourceBinConfirmed { get; private set; }

    public bool IsItemConfirmed { get; private set; }

    public bool IsDestinationBinConfirmed { get; private set; }

    public string? ConfirmedLotNumber { get; private set; }

    public string? ConfirmedBatchNumber { get; private set; }

    public string? ConfirmedSerialNumbers { get; private set; }

    public string? ExceptionReason { get; private set; }

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public string? DemandReferenceType { get; private set; }

    public Guid? DemandReferenceId { get; private set; }

    public string? Remark { get; private set; }

    private CrossDockTask()
    {
    }

    private CrossDockTask(
        Guid id, Guid tenantId, Guid companyId, Guid warehouseTaskId, Guid sourceBinId, Guid destinationBinId,
        string? sourceReferenceType, Guid? sourceReferenceId, string? demandReferenceType, Guid? demandReferenceId,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        WarehouseTaskId = warehouseTaskId;
        SourceBinId = sourceBinId;
        DestinationBinId = destinationBinId;
        Status = CrossDockTaskStatus.Identified;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        DemandReferenceType = demandReferenceType;
        DemandReferenceId = demandReferenceId;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static CrossDockTask Create(
        Guid tenantId, Guid companyId, Guid warehouseTaskId, Guid sourceBinId, Guid destinationBinId,
        string? sourceReferenceType, Guid? sourceReferenceId, string? demandReferenceType, Guid? demandReferenceId,
        string? remark, Guid createdBy)
    {
        if (warehouseTaskId == Guid.Empty)
        {
            throw new DomainException("CROSS_DOCK_WAREHOUSE_TASK_REQUIRED", "A linked Warehouse Task is required.");
        }

        if (sourceBinId == Guid.Empty)
        {
            throw new DomainException("CROSS_DOCK_SOURCE_BIN_REQUIRED", "A Source Bin is required.");
        }

        if (destinationBinId == Guid.Empty)
        {
            throw new DomainException("CROSS_DOCK_DESTINATION_BIN_REQUIRED", "A Destination Bin is required.");
        }

        var task = new CrossDockTask(
            Guid.NewGuid(), tenantId, companyId, warehouseTaskId, sourceBinId, destinationBinId, sourceReferenceType?.Trim(),
            sourceReferenceId, demandReferenceType?.Trim(), demandReferenceId, remark?.Trim(), createdBy);

        task.RaiseDomainEvent(new CrossDockTaskCreated(task.Id, tenantId, companyId, warehouseTaskId, sourceBinId, destinationBinId));

        return task;
    }

    /// <summary>isMatch is pre-computed by the Application layer (the scanned/confirmed Bin's own Id compared
    /// against SourceBinId - Business Rule 5).</summary>
    public void RecordSourceBinConfirmation(bool isMatch, Guid actorId)
    {
        EnsureConfirmable();

        if (!isMatch)
        {
            FlagException("CROSS_DOCK_SOURCE_BIN_MISMATCH", actorId);
            return;
        }

        IsSourceBinConfirmed = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockSourceBinConfirmed(Id));

        TryTransitionToConfirmed();
    }

    /// <summary>isVariantMatch is pre-computed by the Application layer against the linked WarehouseTask's
    /// own Lot/Batch/Serial values (blank expected = auto-match, Business Rule 5). Product mismatch is a hard
    /// rejection handled entirely at the Application layer before this method is ever called - it never
    /// reaches this aggregate, so no state change happens for it (Business Rule 5/Acceptance Criteria).</summary>
    public void RecordItemConfirmation(string? lotNumber, string? batchNumber, string? serialNumbers, bool isVariantMatch, Guid actorId)
    {
        EnsureConfirmable();

        if (!isVariantMatch)
        {
            FlagException("CROSS_DOCK_ITEM_MISMATCH", actorId);
            return;
        }

        ConfirmedLotNumber = lotNumber;
        ConfirmedBatchNumber = batchNumber;
        ConfirmedSerialNumbers = serialNumbers;
        IsItemConfirmed = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockItemConfirmed(Id));

        TryTransitionToConfirmed();
    }

    /// <summary>isMatch is pre-computed by the Application layer (the scanned/confirmed Bin's own Id compared
    /// against DestinationBinId - Business Rule 5).</summary>
    public void RecordDestinationBinConfirmation(bool isMatch, Guid actorId)
    {
        EnsureConfirmable();

        if (!isMatch)
        {
            FlagException("CROSS_DOCK_DESTINATION_BIN_MISMATCH", actorId);
            return;
        }

        IsDestinationBinConfirmed = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockDestinationBinConfirmed(Id));

        TryTransitionToConfirmed();
    }

    /// <summary>Discards all three confirmations and returns to Identified - a fresh three-way confirmation
    /// is always required after resolving (Business Rule 6), never a partial carry-over.</summary>
    public void ResolveException(Guid actorId)
    {
        if (Status != CrossDockTaskStatus.Exception)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_NOT_IN_EXCEPTION", "Only a Task in Exception can be resolved.");
        }

        IsSourceBinConfirmed = false;
        IsItemConfirmed = false;
        IsDestinationBinConfirmed = false;
        ConfirmedLotNumber = null;
        ConfirmedBatchNumber = null;
        ConfirmedSerialNumbers = null;
        ExceptionReason = null;
        Status = CrossDockTaskStatus.Identified;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockExceptionResolved(Id));
    }

    public void Complete(Guid actorId)
    {
        if (Status != CrossDockTaskStatus.Confirmed)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_NOT_CONFIRMED", "Only a Confirmed Task can be completed.");
        }

        Status = CrossDockTaskStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockTaskCompleted(Id));
    }

    /// <summary>Available from any non-terminal Status (Identified/Confirmed/Exception, not Completed) -
    /// mirrors WarehouseTask's own permissive Cancel window (Business Rule 9).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is CrossDockTaskStatus.Completed or CrossDockTaskStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_INVALID_TRANSITION", "A Completed or Cancelled Task can no longer be cancelled.");
        }

        Status = CrossDockTaskStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockTaskCancelled(Id));
    }

    private void TryTransitionToConfirmed()
    {
        if (Status == CrossDockTaskStatus.Identified && IsSourceBinConfirmed && IsItemConfirmed && IsDestinationBinConfirmed)
        {
            Status = CrossDockTaskStatus.Confirmed;
            RaiseDomainEvent(new CrossDockTaskConfirmed(Id));
        }
    }

    private void FlagException(string reason, Guid actorId)
    {
        Status = CrossDockTaskStatus.Exception;
        ExceptionReason = reason;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CrossDockExceptionFlagged(Id, reason));
    }

    private void EnsureConfirmable()
    {
        if (Status != CrossDockTaskStatus.Identified)
        {
            throw new BusinessRuleViolationException(
                "CROSS_DOCK_NOT_CONFIRMABLE", "Only a Task awaiting confirmation (Identified) can record a Source Bin/Item/Destination Bin confirmation.");
        }
    }
}
