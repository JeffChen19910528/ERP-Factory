namespace ERP.Modules.Currency.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Currency Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class CurrencyPermissions
{
    public const string CurrencyCreate = "Currency.Create";
    public const string CurrencyDelete = "Currency.Delete";
    public const string CurrencyRead = "Currency.Read";
    public const string CurrencyUpdate = "Currency.Update";
}
