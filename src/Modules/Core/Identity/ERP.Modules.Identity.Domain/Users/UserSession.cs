using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Users;

/// <summary>
/// Child entity tracking an issued refresh token (specifications/core/User.md: UserSession).
/// Only the refresh token's hash is stored - never the raw token (security-standard.md).
/// </summary>
public sealed class UserSession : Entity<Guid>
{
    public Guid UserId { get; private set; }

    public string RefreshTokenHash { get; private set; } = null!;

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow;

    private UserSession()
    {
    }

    internal UserSession(Guid userId, string refreshTokenHash, DateTimeOffset expiresAt)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        ExpiresAt = expiresAt;
    }

    internal void Revoke() => RevokedAt = DateTimeOffset.UtcNow;
}
