using ERP.Modules.Permission.Domain.Roles.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Permission.Domain.Roles;

/// <summary>
/// Aggregate Root. Roles are the unit of permission assignment - Users never own permissions
/// directly, they inherit them from Roles (security-standard.md). No dedicated Role specification
/// file exists yet; modeled at the minimum shape security-standard.md and User.md require.
/// </summary>
public sealed class Role : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<RolePermission> _permissions = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public bool IsSystemRole { get; private set; }

    public RoleStatus Status { get; private set; }

    public IReadOnlyCollection<RolePermission> Permissions => _permissions.AsReadOnly();

    private Role()
    {
    }

    private Role(Guid id, Guid tenantId, string code, string name, string? description, bool isSystemRole, Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Description = description;
        IsSystemRole = isSystemRole;
        Status = RoleStatus.Active;
        MarkCreated(createdBy);
    }

    public static Role Create(Guid tenantId, string code, string name, string? description, bool isSystemRole, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("ROLE_CODE_REQUIRED", "Role code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("ROLE_NAME_REQUIRED", "Role name is required.");
        }

        var role = new Role(Guid.NewGuid(), tenantId, code.Trim(), name.Trim(), description?.Trim(), isSystemRole, createdBy);
        role.RaiseDomainEvent(new RoleCreated(role.Id, role.TenantId, role.Code, role.Name));
        return role;
    }

    public void Update(string name, string? description, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("ROLE_NAME_REQUIRED", "Role name is required.");
        }

        Name = name.Trim();
        Description = description?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new RoleUpdated(Id));
    }

    public void Disable(Guid actorId)
    {
        if (IsSystemRole)
        {
            throw new BusinessRuleViolationException("SYSTEM_ROLE_IMMUTABLE", "A system role cannot be disabled.");
        }

        if (Status != RoleStatus.Active)
        {
            throw new BusinessRuleViolationException("ROLE_INVALID_TRANSITION", "Only an Active role can be disabled.");
        }

        Status = RoleStatus.Disabled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RoleDisabled(Id));
    }

    public void Enable(Guid actorId)
    {
        if (Status != RoleStatus.Disabled)
        {
            throw new BusinessRuleViolationException("ROLE_INVALID_TRANSITION", "Only a Disabled role can be enabled.");
        }

        Status = RoleStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RoleEnabled(Id));
    }

    public void Archive(Guid actorId)
    {
        if (IsSystemRole)
        {
            throw new BusinessRuleViolationException("SYSTEM_ROLE_IMMUTABLE", "A system role cannot be archived.");
        }

        Status = RoleStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new RoleArchived(Id));
    }

    public void GrantPermission(string permissionCode, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
        {
            throw new DomainException("PERMISSION_CODE_REQUIRED", "Permission code is required.");
        }

        if (_permissions.Any(p => p.PermissionCode == permissionCode))
        {
            throw new BusinessRuleViolationException("PERMISSION_ALREADY_GRANTED", "This permission is already granted to the role.");
        }

        _permissions.Add(new RolePermission(Id, permissionCode, actorId));
        MarkUpdated(actorId);
        RaiseDomainEvent(new PermissionGrantedToRole(Id, permissionCode));
    }

    public void RevokePermission(string permissionCode, Guid actorId)
    {
        var grant = _permissions.FirstOrDefault(p => p.PermissionCode == permissionCode)
            ?? throw new EntityNotFoundException("RolePermission", permissionCode);

        _permissions.Remove(grant);
        MarkUpdated(actorId);
        RaiseDomainEvent(new PermissionRevokedFromRole(Id, permissionCode));
    }
}
