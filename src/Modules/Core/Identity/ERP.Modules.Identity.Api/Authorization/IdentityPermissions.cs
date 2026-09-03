namespace ERP.Modules.Identity.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Identity Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class IdentityPermissions
{
    public const string IdentityUserAssignCompany = "Identity.User.AssignCompany";
    public const string IdentityUserAssignRole = "Identity.User.AssignRole";
    public const string IdentityUserCreate = "Identity.User.Create";
    public const string IdentityUserDelete = "Identity.User.Delete";
    public const string IdentityUserLock = "Identity.User.Lock";
    public const string IdentityUserRead = "Identity.User.Read";
    public const string IdentityUserUnlock = "Identity.User.Unlock";
    public const string IdentityUserUpdate = "Identity.User.Update";
}
