using ERP.SharedKernel.Domain;

namespace ERP.Modules.Permission.Domain.Roles;

/// <summary>Child entity of Role - grants a single Permission.Code (Module.Resource.Action) to the Role.</summary>
public sealed class RolePermission : Entity<Guid>
{
    public Guid RoleId { get; private set; }

    public string PermissionCode { get; private set; } = null!;

    public DateTimeOffset GrantedAt { get; private set; }

    public Guid GrantedBy { get; private set; }

    private RolePermission()
    {
    }

    internal RolePermission(Guid roleId, string permissionCode, Guid grantedBy)
        : base(Guid.NewGuid())
    {
        RoleId = roleId;
        PermissionCode = permissionCode;
        GrantedBy = grantedBy;
        GrantedAt = DateTimeOffset.UtcNow;
    }
}
