namespace ERP.Modules.Product.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Product Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class ProductPermissions
{
    public const string ProductCreate = "Product.Create";
    public const string ProductDelete = "Product.Delete";
    public const string ProductRead = "Product.Read";
    public const string ProductUpdate = "Product.Update";
}
