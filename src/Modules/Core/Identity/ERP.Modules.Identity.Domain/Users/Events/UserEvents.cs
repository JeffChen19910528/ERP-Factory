using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Users.Events;

public sealed record UserCreated(Guid UserId, Guid TenantId, string UserName, string Email) : DomainEvent;

public sealed record UserPasswordChanged(Guid UserId) : DomainEvent;

/// <summary>
/// Raised when a stored password hash is transparently upgraded to a stronger format/parameters
/// (e.g. legacy PBKDF2 -> Argon2id, or Argon2id parameter bump) on a successful login, as opposed to
/// a user-initiated password change (UserPasswordChanged). Kept distinct so audit trails never confuse
/// an automatic format migration with an actual credential change the user requested.
/// </summary>
public sealed record UserPasswordRehashed(Guid UserId) : DomainEvent;

public sealed record UserLocked(Guid UserId, string Reason) : DomainEvent;

public sealed record UserUnlocked(Guid UserId) : DomainEvent;

public sealed record UserDisabled(Guid UserId) : DomainEvent;

public sealed record UserEnabled(Guid UserId) : DomainEvent;

public sealed record UserRoleAssigned(Guid UserId, Guid RoleId) : DomainEvent;

public sealed record UserRoleRemoved(Guid UserId, Guid RoleId) : DomainEvent;

public sealed record UserCompanyAssigned(Guid UserId, Guid CompanyId) : DomainEvent;

public sealed record UserCompanyRemoved(Guid UserId, Guid CompanyId) : DomainEvent;

public sealed record UserLoggedIn(Guid UserId, DateTimeOffset At) : DomainEvent;

public sealed record UserDeleted(Guid UserId) : DomainEvent;

/// <summary>
/// Raised on a failed password verification below the auto-lockout threshold - audit-visible only, not
/// itself an error state. Part of the account-lockout mechanism, structurally separate from
/// <see cref="UserLocked"/> (the admin-invoked, <c>Status</c>-based lock).
/// </summary>
public sealed record UserLoginAttemptFailed(Guid UserId, int FailedLoginAttempts) : DomainEvent;

/// <summary>
/// Raised when repeated failed password verifications reach the configured threshold and the account is
/// temporarily, self-expiringly locked out until <paramref name="LockedUntil"/>. Deliberately distinct from
/// <see cref="UserLocked"/> - never touches <c>Status</c>, never requires an admin action to clear.
/// </summary>
public sealed record UserAutoLocked(Guid UserId, DateTimeOffset LockedUntil) : DomainEvent;

/// <summary>
/// Raised once per <see cref="UserSession"/> actually revoked by <see cref="User.RevokeAllSessions"/>
/// (docs/specifications/usecases/core/TokenRevocation.md Business Rule 1/3) - the account-compromise
/// "log out everywhere" response. Never raised for a session that was already inactive (expired or
/// previously revoked) - <see cref="User.RevokeAllSessions"/> is idempotent.
/// </summary>
public sealed record UserSessionRevoked(Guid UserId, Guid SessionId) : DomainEvent;
