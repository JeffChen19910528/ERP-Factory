namespace ERP.Modules.WarehouseManagement.Domain.Waves;

/// <summary>Mirrors WarehouseTaskPriority's own shape exactly (Business Rule 4, docs/specifications/
/// usecases/warehouse/WavePicking.md) - descriptive/informational only, never written back to any member
/// PickList's or WarehouseTask's own independent Priority field.</summary>
public enum WavePriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}
