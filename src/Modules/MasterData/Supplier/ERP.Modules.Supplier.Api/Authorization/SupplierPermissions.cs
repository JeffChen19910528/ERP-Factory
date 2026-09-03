namespace ERP.Modules.Supplier.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Supplier Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class SupplierPermissions
{
    public const string SupplierBlock = "Supplier.Block";
    public const string SupplierCreate = "Supplier.Create";
    public const string SupplierDelete = "Supplier.Delete";
    public const string SupplierRead = "Supplier.Read";
    public const string SupplierUpdate = "Supplier.Update";
}
