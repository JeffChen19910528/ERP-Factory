using ERP.Modules.Identity.Application.Users.Dtos;
using ERP.Modules.Identity.Domain.Users;

namespace ERP.Modules.Identity.Application.Users.Mapping;

public static class UserMapping
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.UserName,
        user.DisplayName,
        user.Email.Value,
        user.Status.ToString(),
        user.LastLoginAt,
        user.Roles.Select(r => r.RoleId).ToArray(),
        user.Companies.Select(c => c.CompanyId).ToArray(),
        user.Companies.FirstOrDefault(c => c.IsDefault)?.CompanyId);
}
