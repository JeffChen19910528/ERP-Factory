using ERP.SharedKernel.Domain;

namespace ERP.Modules.Permission.Domain.Roles.Events;

public sealed record RoleCreated(Guid RoleId, Guid TenantId, string Code, string Name) : DomainEvent;

public sealed record RoleUpdated(Guid RoleId) : DomainEvent;

public sealed record RoleDisabled(Guid RoleId) : DomainEvent;

public sealed record RoleEnabled(Guid RoleId) : DomainEvent;

public sealed record RoleArchived(Guid RoleId) : DomainEvent;

public sealed record PermissionGrantedToRole(Guid RoleId, string PermissionCode) : DomainEvent;

public sealed record PermissionRevokedFromRole(Guid RoleId, string PermissionCode) : DomainEvent;
