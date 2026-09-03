using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;

/// <summary>
/// Aggregate Root. Physical execution work moving stock between two Bins inside one Warehouse - Put-away,
/// Picking, Movement, or Replenishment (see docs/specifications/usecases/warehouse/WarehouseTask.md). Lives
/// in the same module as Bin (sibling folder, not a separate module) so it can reference Bin/IBinRepository
/// directly - no HTTP hop.
///
/// This aggregate never calls Inventory's Posting Service and has no knowledge of it at all: a Bin-to-Bin
/// move within one Warehouse changes zero Warehouse-level On-Hand Quantity (Inventory's Stock Ledger has no
/// Bin-level granularity), so there is nothing to post (Business Rule 7). Whatever Warehouse-level quantity
/// change a Task's optional SourceReferenceType/SourceReferenceId document represents was already posted by
/// that document's own Complete action, independent of this aggregate.
/// </summary>
public sealed class WarehouseTask : CompanyOwnedAggregateRoot<Guid>
{
    public WarehouseTaskType TaskType { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    public string? SerialNumbers { get; private set; }

    public Guid? SourceBinId { get; private set; }

    public Guid? DestinationBinId { get; private set; }

    public WarehouseTaskPriority Priority { get; private set; }

    public WarehouseTaskStatus Status { get; private set; }

    public Guid? AssignedToUserId { get; private set; }

    public string? AssignedToUserName { get; private set; }

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public string? Remark { get; private set; }

    private WarehouseTask()
    {
    }

    private WarehouseTask(
        Guid id, Guid tenantId, Guid companyId, WarehouseTaskType taskType, Guid warehouseId, Guid productId,
        decimal quantity, string? lotNumber, string? batchNumber, string? serialNumbers, Guid? sourceBinId,
        Guid? destinationBinId, WarehouseTaskPriority priority, string? sourceReferenceType, Guid? sourceReferenceId,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        TaskType = taskType;
        WarehouseId = warehouseId;
        ProductId = productId;
        Quantity = quantity;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        SerialNumbers = serialNumbers;
        SourceBinId = sourceBinId;
        DestinationBinId = destinationBinId;
        Priority = priority;
        Status = WarehouseTaskStatus.Pending;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static WarehouseTask Create(
        Guid tenantId, Guid companyId, WarehouseTaskType taskType, Guid warehouseId, Guid productId, decimal quantity,
        string? lotNumber, string? batchNumber, string? serialNumbers, Guid? sourceBinId, Guid? destinationBinId,
        WarehouseTaskPriority priority, string? sourceReferenceType, Guid? sourceReferenceId, string? remark,
        Guid createdBy)
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("WAREHOUSE_TASK_WAREHOUSE_REQUIRED", "A Warehouse is required.");
        }

        if (productId == Guid.Empty)
        {
            throw new DomainException("WAREHOUSE_TASK_PRODUCT_REQUIRED", "A Product is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("WAREHOUSE_TASK_QUANTITY_MUST_BE_POSITIVE", "Quantity must be strictly positive.");
        }

        ValidateBinRequirement(taskType, sourceBinId, destinationBinId);

        if (sourceBinId.HasValue && destinationBinId.HasValue && sourceBinId.Value == destinationBinId.Value)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_TASK_SAME_BIN", "Source and Destination Bin must differ.");
        }

        var task = new WarehouseTask(
            Guid.NewGuid(), tenantId, companyId, taskType, warehouseId, productId, quantity, lotNumber?.Trim(),
            batchNumber?.Trim(), serialNumbers?.Trim(), sourceBinId, destinationBinId, priority,
            sourceReferenceType?.Trim(), sourceReferenceId, remark?.Trim(), createdBy);

        task.RaiseDomainEvent(new WarehouseTaskCreated(task.Id, tenantId, companyId, taskType, warehouseId, productId, quantity));

        return task;
    }

    private static void ValidateBinRequirement(WarehouseTaskType taskType, Guid? sourceBinId, Guid? destinationBinId)
    {
        switch (taskType)
        {
            case WarehouseTaskType.PutAway:
                if (!destinationBinId.HasValue)
                {
                    throw new DomainException("WAREHOUSE_TASK_DESTINATION_BIN_REQUIRED", "A Put-away Task requires a Destination Bin.");
                }

                break;
            case WarehouseTaskType.Picking:
                if (!sourceBinId.HasValue)
                {
                    throw new DomainException("WAREHOUSE_TASK_SOURCE_BIN_REQUIRED", "A Picking Task requires a Source Bin.");
                }

                break;
            case WarehouseTaskType.Movement:
            case WarehouseTaskType.Replenishment:
            case WarehouseTaskType.CrossDock:
                if (!sourceBinId.HasValue || !destinationBinId.HasValue)
                {
                    throw new DomainException(
                        "WAREHOUSE_TASK_SOURCE_AND_DESTINATION_BIN_REQUIRED",
                        "A Movement, Replenishment, or Cross Dock Task requires both a Source Bin and a Destination Bin.");
                }

                break;
        }
    }

    /// <summary>May be called again to reassign - Status does not revert to Assigned when already
    /// InProgress (Business Rule 4/Edge Cases).</summary>
    public void Assign(Guid assignedToUserId, string assignedToUserName, Guid actorId)
    {
        EnsureNotTerminal();

        AssignedToUserId = assignedToUserId;
        AssignedToUserName = assignedToUserName;

        if (Status == WarehouseTaskStatus.Pending)
        {
            Status = WarehouseTaskStatus.Assigned;
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseTaskAssigned(Id, assignedToUserId, assignedToUserName));
    }

    public void ChangePriority(WarehouseTaskPriority newPriority, Guid actorId)
    {
        EnsureNotTerminal();

        if (Priority == newPriority)
        {
            return;
        }

        var previous = Priority;
        Priority = newPriority;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseTaskPriorityChanged(Id, previous, newPriority));
    }

    public void Start(Guid actorId)
    {
        if (Status != WarehouseTaskStatus.Assigned)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_TASK_INVALID_TRANSITION", "Only an Assigned Task can be started.");
        }

        Status = WarehouseTaskStatus.InProgress;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseTaskStarted(Id));
    }

    public void Complete(Guid actorId)
    {
        if (Status != WarehouseTaskStatus.InProgress)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_TASK_INVALID_TRANSITION", "Only an InProgress Task can be completed.");
        }

        Status = WarehouseTaskStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseTaskCompleted(Id));
    }

    public void Cancel(Guid actorId)
    {
        EnsureNotTerminal();

        Status = WarehouseTaskStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseTaskCancelled(Id));
    }

    private void EnsureNotTerminal()
    {
        if (Status is WarehouseTaskStatus.Completed or WarehouseTaskStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_TASK_INVALID_TRANSITION", "A Completed or Cancelled Task can no longer be modified.");
        }
    }
}
