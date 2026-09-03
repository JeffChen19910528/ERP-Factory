namespace ERP.Modules.Permission.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Permission Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class PermissionPermissions
{
    public const string PermissionCatalogRead = "Permission.Catalog.Read";
    public const string PermissionCatalogRegister = "Permission.Catalog.Register";
    public const string PermissionRoleAssignPermission = "Permission.Role.AssignPermission";
    public const string PermissionRoleCreate = "Permission.Role.Create";
    public const string PermissionRoleDelete = "Permission.Role.Delete";
    public const string PermissionRoleRead = "Permission.Role.Read";
    public const string PermissionRoleUpdate = "Permission.Role.Update";
}
