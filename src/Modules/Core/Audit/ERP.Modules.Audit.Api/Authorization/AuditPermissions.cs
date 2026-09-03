namespace ERP.Modules.Audit.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Audit Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class AuditPermissions
{
    public const string AuditRead = "Audit.Read";
}
