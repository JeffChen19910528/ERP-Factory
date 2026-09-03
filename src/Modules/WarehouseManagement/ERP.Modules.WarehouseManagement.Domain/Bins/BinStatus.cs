namespace ERP.Modules.WarehouseManagement.Domain.Bins;

/// <summary>Only <see cref="Active"/> is Available (Business Rule 6). Transitions are explicit commands,
/// never a raw enum setter (Business Rule 4).</summary>
public enum BinStatus
{
    Active = 0,
    Blocked = 1,
    Full = 2,
    Maintenance = 3,
    Inactive = 4
}
