using System.Security.Cryptography;
using System.Text;
using ERP.BuildingBlocks.Security.Jwt;
using ERP.Modules.Identity.Application.Contracts;

namespace ERP.Modules.Identity.Infrastructure.Security;

public sealed class AuthTokenIssuer(IJwtTokenService jwtTokenService) : IAuthTokenIssuer
{
    public IssuedTokenResult IssueTokens(
        Guid userId,
        string userName,
        Guid tenantId,
        Guid? companyId,
        IReadOnlyCollection<string> permissions)
    {
        var tokens = jwtTokenService.IssueTokens(new AccessTokenRequest(userId, userName, tenantId, companyId, permissions));

        return new IssuedTokenResult(
            tokens.AccessToken,
            tokens.AccessTokenExpiresAt,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAt);
    }

    /// <summary>Only the hash is persisted (UserSession.RefreshTokenHash) - the raw refresh token is never stored.</summary>
    public string HashRefreshToken(string refreshToken) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
