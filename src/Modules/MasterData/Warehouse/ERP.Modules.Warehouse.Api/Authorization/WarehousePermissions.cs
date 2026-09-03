namespace ERP.Modules.Warehouse.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Warehouse Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class WarehousePermissions
{
    public const string WarehouseCreate = "Warehouse.Create";
    public const string WarehouseDelete = "Warehouse.Delete";
    public const string WarehouseRead = "Warehouse.Read";
    public const string WarehouseUpdate = "Warehouse.Update";
}
