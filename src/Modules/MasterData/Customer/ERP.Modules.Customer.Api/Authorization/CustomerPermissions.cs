namespace ERP.Modules.Customer.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Customer Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class CustomerPermissions
{
    public const string CustomerBlock = "Customer.Block";
    public const string CustomerChangeCreditLimit = "Customer.ChangeCreditLimit";
    public const string CustomerCreate = "Customer.Create";
    public const string CustomerDelete = "Customer.Delete";
    public const string CustomerRead = "Customer.Read";
    public const string CustomerUpdate = "Customer.Update";
}
