namespace ERP.Modules.Permission.Application.Roles.Dtos;

public sealed record RoleDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsSystemRole,
    string Status,
    IReadOnlyCollection<string> Permissions);
