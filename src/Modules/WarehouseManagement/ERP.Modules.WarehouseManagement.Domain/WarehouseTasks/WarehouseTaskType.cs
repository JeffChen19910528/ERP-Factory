namespace ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;

/// <summary>Immutable after Create - each type has its own Bin requirement (Business Rule 2,
/// docs/specifications/usecases/warehouse/WarehouseTask.md).</summary>
public enum WarehouseTaskType
{
    PutAway = 0,
    Picking = 1,
    Movement = 2,
    Replenishment = 3,
    CrossDock = 4
}
