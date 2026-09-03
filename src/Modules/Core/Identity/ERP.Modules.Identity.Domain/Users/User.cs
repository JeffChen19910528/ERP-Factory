using ERP.Modules.Identity.Domain.Users.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Identity.Domain.Users;

/// <summary>
/// Aggregate Root per specifications/core/User.md. A User always belongs to one Tenant, may belong to
/// multiple Companies, may have multiple Roles, and never owns permissions directly - those are
/// inherited from Roles (owned by the Permission module).
/// </summary>
public sealed class User : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<UserCompany> _companies = [];
    private readonly List<UserRole> _roles = [];
    private readonly List<UserSession> _sessions = [];

    public string UserName { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    public Email Email { get; private set; } = null!;

    public string? Phone { get; private set; }

    public string PasswordHash { get; private set; } = null!;

    public UserStatus Status { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public DateTimeOffset? LastPasswordChangedAt { get; private set; }

    /// <summary>
    /// Consecutive failed login attempts since the last successful login or the last auto-lockout,
    /// whichever is more recent. Structurally independent of <see cref="Status"/> - see
    /// <see cref="RecordFailedLoginAttempt"/>'s own doc comment for why this must never be conflated
    /// with the admin-invoked <see cref="Lock"/>/<see cref="Unlock"/> mechanism.
    /// </summary>
    public int FailedLoginAttempts { get; private set; }

    /// <summary>
    /// When set and in the future, login is rejected via <see cref="IsLockedOut"/> regardless of
    /// <see cref="Status"/> or password correctness. Self-expiring - never requires an admin action to
    /// clear, unlike <see cref="Status"/> = <see cref="UserStatus.Locked"/>.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; private set; }

    public IReadOnlyCollection<UserCompany> Companies => _companies.AsReadOnly();

    public IReadOnlyCollection<UserRole> Roles => _roles.AsReadOnly();

    public IReadOnlyCollection<UserSession> Sessions => _sessions.AsReadOnly();

    private User()
    {
    }

    private User(Guid id, Guid tenantId, string userName, string displayName, Email email, string passwordHash, Guid createdBy)
        : base(id, tenantId)
    {
        UserName = userName;
        DisplayName = displayName;
        Email = email;
        PasswordHash = passwordHash;
        Status = UserStatus.Active;
        MarkCreated(createdBy);
    }

    public static User Create(
        Guid tenantId,
        string userName,
        string displayName,
        string emailValue,
        string plainTextPassword,
        Guid initialCompanyId,
        Guid initialRoleId,
        IPasswordHasher passwordHasher,
        Guid createdBy)
    {
        if (userName is null || userName.Trim().Length is < 5 or > 50)
        {
            throw new DomainException("USERNAME_INVALID", "Username must be between 5 and 50 characters.");
        }

        var email = Email.Create(emailValue);

        if (string.IsNullOrWhiteSpace(plainTextPassword))
        {
            throw new DomainException("PASSWORD_REQUIRED", "Password is required.");
        }

        var user = new User(
            Guid.NewGuid(),
            tenantId,
            userName.Trim(),
            string.IsNullOrWhiteSpace(displayName) ? userName.Trim() : displayName.Trim(),
            email,
            passwordHasher.Hash(plainTextPassword),
            createdBy);

        user.LastPasswordChangedAt = DateTimeOffset.UtcNow;
        user._companies.Add(new UserCompany(user.Id, initialCompanyId, isDefault: true));
        user._roles.Add(new UserRole(user.Id, initialRoleId, createdBy));

        user.RaiseDomainEvent(new UserCreated(user.Id, user.TenantId, user.UserName, user.Email.Value));
        return user;
    }

    public bool VerifyPassword(string plainTextPassword, IPasswordHasher passwordHasher) =>
        Status is UserStatus.Active && passwordHasher.Verify(plainTextPassword, PasswordHash);

    public bool CanLogIn() => Status == UserStatus.Active;

    public void RecordLogin()
    {
        LastLoginAt = DateTimeOffset.UtcNow;
        // A legitimate login always clears any prior failed-attempt history - never accumulating
        // across unrelated login sessions (account-lockout spec Business Rule 3).
        FailedLoginAttempts = 0;
        LockedUntil = null;
        RaiseDomainEvent(new UserLoggedIn(Id, LastLoginAt.Value));
    }

    /// <summary>
    /// True while an auto-lockout (see <see cref="RecordFailedLoginAttempt"/>) is still in effect.
    /// Deliberately independent of <see cref="Status"/> - a permanently admin-<see cref="Lock"/>ed
    /// user is rejected by <see cref="VerifyPassword"/>/<see cref="CanLogIn"/> already; this method
    /// exists solely for the separate, temporary, self-expiring auto-lockout mechanism (account-lockout
    /// spec Business Rule 1).
    /// </summary>
    public bool IsLockedOut() => LockedUntil.HasValue && LockedUntil.Value > DateTimeOffset.UtcNow;

    /// <summary>
    /// Records one failed password verification attempt. Pure domain logic - the caller
    /// (<c>LoginCommandHandler</c>) supplies <paramref name="maxAttempts"/>/<paramref name="lockoutDuration"/>
    /// as primitives read from <c>AccountLockoutOptions</c>, the same way <c>Account.Create</c> receives its
    /// parent <c>AccountGroup</c> as a primitive rather than the Domain touching a repository/options
    /// directly. Reaching <paramref name="maxAttempts"/> sets <see cref="LockedUntil"/>
    /// <paramref name="lockoutDuration"/> in the future and resets <see cref="FailedLoginAttempts"/> to 0 (a
    /// fresh counting window begins once the lockout itself expires), raising <see cref="UserAutoLocked"/>.
    /// Below the threshold only <see cref="UserLoginAttemptFailed"/> is raised - audit-visible, not itself an
    /// error state. Deliberately never touches <see cref="Status"/> (account-lockout spec Business Rule 1).
    /// </summary>
    public void RecordFailedLoginAttempt(int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginAttempts++;

        if (FailedLoginAttempts >= maxAttempts)
        {
            LockedUntil = DateTimeOffset.UtcNow + lockoutDuration;
            FailedLoginAttempts = 0;
            RaiseDomainEvent(new UserAutoLocked(Id, LockedUntil.Value));
            return;
        }

        RaiseDomainEvent(new UserLoginAttemptFailed(Id, FailedLoginAttempts));
    }

    public void ChangePassword(string newPlainTextPassword, IPasswordHasher passwordHasher, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(newPlainTextPassword))
        {
            throw new DomainException("PASSWORD_REQUIRED", "Password is required.");
        }

        PasswordHash = passwordHasher.Hash(newPlainTextPassword);
        LastPasswordChangedAt = DateTimeOffset.UtcNow;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserPasswordChanged(Id));
    }

    /// <summary>
    /// Transparently upgrades the stored hash format/parameters (e.g. legacy PBKDF2 -> Argon2id, or an
    /// Argon2id parameter bump) after a successful login - never call this for a user-initiated password
    /// change (use <see cref="ChangePassword"/> instead). Does not touch <see cref="LastPasswordChangedAt"/>
    /// and raises a distinct <see cref="UserPasswordRehashed"/> event so this stays auditable without being
    /// mistaken for the user having changed their credentials.
    /// </summary>
    public void RehashPassword(string newPasswordHash, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
        {
            throw new DomainException("PASSWORD_REQUIRED", "Password is required.");
        }

        PasswordHash = newPasswordHash;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserPasswordRehashed(Id));
    }

    public void Lock(string reason, Guid actorId)
    {
        if (Status is UserStatus.Disabled or UserStatus.Archived)
        {
            throw new BusinessRuleViolationException("USER_INVALID_TRANSITION", $"Cannot lock a user in {Status} status.");
        }

        Status = UserStatus.Locked;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserLocked(Id, reason));
    }

    public void Unlock(Guid actorId)
    {
        if (Status != UserStatus.Locked)
        {
            throw new BusinessRuleViolationException("USER_INVALID_TRANSITION", "Only a Locked user can be unlocked.");
        }

        Status = UserStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserUnlocked(Id));
    }

    public void Disable(Guid actorId)
    {
        if (Status == UserStatus.Archived)
        {
            throw new BusinessRuleViolationException("USER_INVALID_TRANSITION", "An archived user cannot be disabled.");
        }

        Status = UserStatus.Disabled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserDisabled(Id));
    }

    public void Enable(Guid actorId)
    {
        if (Status != UserStatus.Disabled)
        {
            throw new BusinessRuleViolationException("USER_INVALID_TRANSITION", "Only a Disabled user can be enabled.");
        }

        Status = UserStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserEnabled(Id));
    }

    public void AssignRole(Guid roleId, Guid actorId)
    {
        if (_roles.Any(r => r.RoleId == roleId))
        {
            throw new BusinessRuleViolationException("ROLE_ALREADY_ASSIGNED", "This role is already assigned to the user.");
        }

        _roles.Add(new UserRole(Id, roleId, actorId));
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserRoleAssigned(Id, roleId));
    }

    public void RemoveRole(Guid roleId, Guid actorId)
    {
        var role = _roles.FirstOrDefault(r => r.RoleId == roleId)
            ?? throw new EntityNotFoundException("UserRole", roleId);

        if (_roles.Count == 1)
        {
            throw new BusinessRuleViolationException("USER_REQUIRES_ROLE", "At least one Role is required.");
        }

        _roles.Remove(role);
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserRoleRemoved(Id, roleId));
    }

    public void AssignCompany(Guid companyId, bool isDefault, Guid actorId)
    {
        if (_companies.Any(c => c.CompanyId == companyId))
        {
            throw new BusinessRuleViolationException("COMPANY_ALREADY_ASSIGNED", "This company is already assigned to the user.");
        }

        if (isDefault)
        {
            foreach (var existing in _companies)
            {
                existing.ClearDefault();
            }
        }

        _companies.Add(new UserCompany(Id, companyId, isDefault));
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserCompanyAssigned(Id, companyId));
    }

    public void RemoveCompany(Guid companyId, Guid actorId)
    {
        var company = _companies.FirstOrDefault(c => c.CompanyId == companyId)
            ?? throw new EntityNotFoundException("UserCompany", companyId);

        if (_companies.Count == 1)
        {
            throw new BusinessRuleViolationException("USER_REQUIRES_COMPANY", "At least one Company is required.");
        }

        _companies.Remove(company);
        MarkUpdated(actorId);
        RaiseDomainEvent(new UserCompanyRemoved(Id, companyId));
    }

    public UserSession IssueSession(string refreshTokenHash, DateTimeOffset expiresAt)
    {
        var session = new UserSession(Id, refreshTokenHash, expiresAt);
        _sessions.Add(session);
        return session;
    }

    public UserSession? FindActiveSession(string refreshTokenHash) =>
        _sessions.FirstOrDefault(s => s.IsActive && s.RefreshTokenHash == refreshTokenHash);

    public void RevokeSession(Guid sessionId)
    {
        var session = _sessions.FirstOrDefault(s => s.Id == sessionId)
            ?? throw new EntityNotFoundException("UserSession", sessionId);
        session.Revoke();
    }

    /// <summary>
    /// Revokes every currently-active session (docs/specifications/usecases/core/TokenRevocation.md
    /// Business Rule 1/3) - the account-compromise "log out everywhere" response. Idempotent: sessions
    /// that are already inactive (previously revoked or naturally expired) are left untouched and raise
    /// no event; calling this with zero active sessions is a silent no-op, never throws.
    /// </summary>
    public void RevokeAllSessions()
    {
        foreach (var session in _sessions.Where(s => s.IsActive))
        {
            session.Revoke();
            RaiseDomainEvent(new UserSessionRevoked(Id, session.Id));
        }
    }

    public void Delete(Guid actorId, bool actorIsSelf)
    {
        if (actorIsSelf)
        {
            throw new BusinessRuleViolationException("SELF_DELETE_FORBIDDEN", "An administrator cannot delete himself.");
        }

        Status = UserStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new UserDeleted(Id));
    }
}
