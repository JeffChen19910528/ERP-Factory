namespace ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;

/// <summary>Pending -> Assigned -> InProgress -> Completed; Cancel available from any non-terminal state
/// (Business Rule 5, docs/specifications/usecases/warehouse/WarehouseTask.md).</summary>
public enum WarehouseTaskStatus
{
    Pending = 0,
    Assigned = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}
