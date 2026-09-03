using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Domain.Roles;

namespace ERP.Modules.Permission.Application.Roles.Mapping;

public static class RoleMapping
{
    public static RoleDto ToDto(this Role role) => new(
        role.Id,
        role.Code,
        role.Name,
        role.Description,
        role.IsSystemRole,
        role.Status.ToString(),
        role.Permissions.Select(p => p.PermissionCode).ToArray());
}
