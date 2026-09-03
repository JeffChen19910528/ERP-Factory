namespace ERP.BuildingBlocks.Security.Jwt;

public sealed record AccessTokenRequest(
    Guid UserId,
    string UserName,
    Guid TenantId,
    Guid? CompanyId,
    IReadOnlyCollection<string> Permissions);

public sealed record IssuedTokens(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);

/// <summary>Issues JWT access tokens and opaque refresh tokens (security-standard.md: JWT 15min / Refresh 7 days).</summary>
public interface IJwtTokenService
{
    IssuedTokens IssueTokens(AccessTokenRequest request);

    string GenerateRefreshToken();
}
