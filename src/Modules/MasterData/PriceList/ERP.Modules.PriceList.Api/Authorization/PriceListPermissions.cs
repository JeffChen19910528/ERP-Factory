namespace ERP.Modules.PriceList.Api.Authorization;

/// <summary>
/// Authorization policy codes used by PriceList Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class PriceListPermissions
{
    public const string PriceListCreate = "PriceList.Create";
    public const string PriceListDelete = "PriceList.Delete";
    public const string PriceListRead = "PriceList.Read";
    public const string PriceListUpdate = "PriceList.Update";
}
