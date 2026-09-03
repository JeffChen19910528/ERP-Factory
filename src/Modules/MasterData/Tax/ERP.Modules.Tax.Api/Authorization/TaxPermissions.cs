namespace ERP.Modules.Tax.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Tax Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class TaxPermissions
{
    public const string TaxCreate = "Tax.Create";
    public const string TaxDelete = "Tax.Delete";
    public const string TaxRead = "Tax.Read";
    public const string TaxUpdate = "Tax.Update";
}
