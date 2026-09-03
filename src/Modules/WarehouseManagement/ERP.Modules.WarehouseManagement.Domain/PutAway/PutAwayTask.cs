using ERP.Modules.WarehouseManagement.Domain.PutAway.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.PutAway;

/// <summary>
/// Aggregate Root. A thin companion to an existing WarehouseTask (Business Rule 1, docs/specifications/
/// usecases/warehouse/PutAway.md) - WarehouseTask remains the canonical "what/where/qty" execution record
/// for every TaskType; PutAwayTask owns only the concerns specific to Put-away: Strategy, Suggested Bin,
/// confirmation state, and Exception handling. Confirmation requires two independent facts (Business Rule
/// 3): a Bin confirmation and an Item confirmation, both without mismatch, before reaching Confirmed.
/// Comparisons against the linked WarehouseTask's own expected values happen at the Application layer
/// (which has both records loaded) - this aggregate only records the already-computed match/mismatch
/// outcome, mirroring how WarehouseTask itself validates cross-aggregate Bin/Warehouse membership at its
/// own Application layer, not inside the aggregate.
/// </summary>
public sealed class PutAwayTask : CompanyOwnedAggregateRoot<Guid>
{
    public Guid WarehouseTaskId { get; private set; }

    public PutAwayStrategy Strategy { get; private set; }

    public Guid SuggestedBinId { get; private set; }

    public bool IsDirected { get; private set; }

    public PutAwayTaskStatus Status { get; private set; }

    public Guid? ConfirmedBinId { get; private set; }

    public bool IsItemConfirmed { get; private set; }

    public string? ConfirmedLotNumber { get; private set; }

    public string? ConfirmedBatchNumber { get; private set; }

    public string? ConfirmedSerialNumbers { get; private set; }

    public string? ExceptionReason { get; private set; }

    private PutAwayTask()
    {
    }

    private PutAwayTask(
        Guid id, Guid tenantId, Guid companyId, Guid warehouseTaskId, PutAwayStrategy strategy, Guid suggestedBinId,
        bool isDirected, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        WarehouseTaskId = warehouseTaskId;
        Strategy = strategy;
        SuggestedBinId = suggestedBinId;
        IsDirected = isDirected;
        Status = PutAwayTaskStatus.Suggested;
        MarkCreated(createdBy);
    }

    public static PutAwayTask Create(
        Guid tenantId, Guid companyId, Guid warehouseTaskId, PutAwayStrategy strategy, Guid suggestedBinId, bool isDirected, Guid createdBy)
    {
        if (warehouseTaskId == Guid.Empty)
        {
            throw new DomainException("PUT_AWAY_WAREHOUSE_TASK_REQUIRED", "A linked Warehouse Task is required.");
        }

        if (suggestedBinId == Guid.Empty)
        {
            throw new DomainException("PUT_AWAY_SUGGESTED_BIN_REQUIRED", "A Suggested Bin is required.");
        }

        var task = new PutAwayTask(Guid.NewGuid(), tenantId, companyId, warehouseTaskId, strategy, suggestedBinId, isDirected, createdBy);

        task.RaiseDomainEvent(new PutAwayTaskCreated(task.Id, tenantId, companyId, warehouseTaskId, suggestedBinId));

        return task;
    }

    /// <summary>isMatch is pre-computed by the Application layer (Directed requires an exact match against
    /// SuggestedBinId; Manual accepts any Bin - Business Rule 4).</summary>
    public void RecordBinConfirmation(Guid confirmedBinId, bool isMatch, Guid actorId)
    {
        EnsureConfirmable();

        if (!isMatch)
        {
            FlagException("PUT_AWAY_BIN_MISMATCH", actorId);
            return;
        }

        ConfirmedBinId = confirmedBinId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PutAwayBinConfirmed(Id, confirmedBinId));

        TryTransitionToConfirmed(actorId);
    }

    /// <summary>isMatch is pre-computed by the Application layer against the linked WarehouseTask's own
    /// Lot/Batch/Serial values (Business Rule 5).</summary>
    public void RecordItemConfirmation(string? lotNumber, string? batchNumber, string? serialNumbers, bool isMatch, Guid actorId)
    {
        EnsureConfirmable();

        if (!isMatch)
        {
            FlagException("PUT_AWAY_ITEM_MISMATCH", actorId);
            return;
        }

        ConfirmedLotNumber = lotNumber;
        ConfirmedBatchNumber = batchNumber;
        ConfirmedSerialNumbers = serialNumbers;
        IsItemConfirmed = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PutAwayItemConfirmed(Id));

        TryTransitionToConfirmed(actorId);
    }

    /// <summary>Discards any partial confirmation and returns to Suggested - a fresh Bin+Item confirmation
    /// pair is always required after resolving (Business Rule 6), never a partial carry-over.</summary>
    public void ResolveException(Guid actorId)
    {
        if (Status != PutAwayTaskStatus.Exception)
        {
            throw new BusinessRuleViolationException("PUT_AWAY_NOT_IN_EXCEPTION", "Only a Task in Exception can be resolved.");
        }

        ConfirmedBinId = null;
        IsItemConfirmed = false;
        ConfirmedLotNumber = null;
        ConfirmedBatchNumber = null;
        ConfirmedSerialNumbers = null;
        ExceptionReason = null;
        Status = PutAwayTaskStatus.Suggested;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PutAwayExceptionResolved(Id));
    }

    public void Complete(Guid actorId)
    {
        if (Status != PutAwayTaskStatus.Confirmed)
        {
            throw new BusinessRuleViolationException("PUT_AWAY_NOT_CONFIRMED", "Only a Confirmed Task can be completed.");
        }

        Status = PutAwayTaskStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PutAwayTaskCompleted(Id));
    }

    private void TryTransitionToConfirmed(Guid actorId)
    {
        if (Status == PutAwayTaskStatus.Suggested && ConfirmedBinId.HasValue && IsItemConfirmed)
        {
            Status = PutAwayTaskStatus.Confirmed;
            RaiseDomainEvent(new PutAwayTaskConfirmed(Id));
        }
    }

    private void FlagException(string reason, Guid actorId)
    {
        Status = PutAwayTaskStatus.Exception;
        ExceptionReason = reason;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PutAwayExceptionFlagged(Id, reason));
    }

    private void EnsureConfirmable()
    {
        if (Status != PutAwayTaskStatus.Suggested)
        {
            throw new BusinessRuleViolationException("PUT_AWAY_NOT_CONFIRMABLE", "Only a Task awaiting confirmation (Suggested) can record a Bin/Item confirmation.");
        }
    }
}
