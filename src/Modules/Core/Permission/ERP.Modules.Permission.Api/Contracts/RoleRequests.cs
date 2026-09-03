namespace ERP.Modules.Permission.Api.Contracts;

public sealed record CreateRoleRequest(string Code, string Name, string? Description);

public sealed record UpdateRoleRequest(string Name, string? Description);

public sealed record GrantPermissionRequest(string PermissionCode);

public sealed record RegisterPermissionRequest(string Module, string Resource, string Action, string? Description);
