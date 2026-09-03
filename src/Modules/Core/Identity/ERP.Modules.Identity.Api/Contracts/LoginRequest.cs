namespace ERP.Modules.Identity.Api.Contracts;

public sealed record LoginRequest(Guid TenantId, string UserName, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record CreateUserRequest(
    string UserName,
    string DisplayName,
    string Email,
    string Password,
    Guid InitialCompanyId,
    Guid InitialRoleId);

public sealed record ChangePasswordRequest(string NewPassword);

public sealed record LockUserRequest(string Reason);

public sealed record AssignRoleRequest(Guid RoleId);

public sealed record AssignCompanyRequest(Guid CompanyId, bool IsDefault);
