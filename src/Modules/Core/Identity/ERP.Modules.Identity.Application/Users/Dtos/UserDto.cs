namespace ERP.Modules.Identity.Application.Users.Dtos;

public sealed record UserDto(
    Guid Id,
    string UserName,
    string DisplayName,
    string Email,
    string Status,
    DateTimeOffset? LastLoginAt,
    IReadOnlyCollection<Guid> RoleIds,
    IReadOnlyCollection<Guid> CompanyIds,
    Guid? DefaultCompanyId);
