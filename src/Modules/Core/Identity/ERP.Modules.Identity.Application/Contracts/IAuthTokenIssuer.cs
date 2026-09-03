namespace ERP.Modules.Identity.Application.Contracts;

public sealed record IssuedTokenResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

/// <summary>
/// Application-layer port for token issuance. Implemented in Infrastructure by adapting to
/// ERP.BuildingBlocks.Security.Jwt.IJwtTokenService - keeps Application decoupled from the ASP.NET
/// Core security stack (coding-standard.md: business rules never depend on infrastructure).
/// </summary>
public interface IAuthTokenIssuer
{
    IssuedTokenResult IssueTokens(Guid userId, string userName, Guid tenantId, Guid? companyId, IReadOnlyCollection<string> permissions);

    string HashRefreshToken(string refreshToken);
}
