namespace ERP.Modules.WarehouseManagement.Domain.Bins;

/// <summary>Describes the operational purpose of a Bin (Business Rule 3,
/// docs/specifications/usecases/warehouse/BinLocationManagement.md).</summary>
public enum BinType
{
    Storage = 0,
    Picking = 1,
    Staging = 2,
    Receiving = 3,
    Shipping = 4,
    Quarantine = 5,
    Damage = 6,
    Returns = 7
}
