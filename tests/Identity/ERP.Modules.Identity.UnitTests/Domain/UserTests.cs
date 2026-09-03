using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Identity.UnitTests.Domain;

public class UserTests
{
    private readonly TestPasswordHasher _hasher = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid RoleId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private User CreateUser() => User.Create(
        TenantId, "john.doe", "John Doe", "john@example.com", "P@ssw0rd123!", CompanyId, RoleId, _hasher, ActorId);

    [Fact]
    public void Create_Should_CreateSuccessfully_When_InputIsValid()
    {
        var user = CreateUser();

        user.UserName.Should().Be("john.doe");
        user.Email.Value.Should().Be("john@example.com");
        user.Status.Should().Be(UserStatus.Active);
        user.Companies.Should().ContainSingle(c => c.CompanyId == CompanyId && c.IsDefault);
        user.Roles.Should().ContainSingle(r => r.RoleId == RoleId);
        user.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "UserCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_UserNameTooShort()
    {
        var act = () => User.Create(TenantId, "abc", "abc", "a@b.com", "P@ssw0rd123!", CompanyId, RoleId, _hasher, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "USERNAME_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_EmailInvalid()
    {
        var act = () => User.Create(TenantId, "john.doe", "John", "not-an-email", "P@ssw0rd123!", CompanyId, RoleId, _hasher, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EMAIL_INVALID");
    }

    [Fact]
    public void VerifyPassword_Should_ReturnTrue_When_PasswordMatchesAndUserActive()
    {
        var user = CreateUser();

        user.VerifyPassword("P@ssw0rd123!", _hasher).Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_Should_ReturnFalse_When_UserLocked()
    {
        var user = CreateUser();
        user.Lock("suspicious activity", ActorId);

        user.VerifyPassword("P@ssw0rd123!", _hasher).Should().BeFalse();
    }

    [Fact]
    public void Lock_Should_TransitionToLocked_When_Active()
    {
        var user = CreateUser();

        user.Lock("too many attempts", ActorId);

        user.Status.Should().Be(UserStatus.Locked);
        user.CanLogIn().Should().BeFalse();
    }

    [Fact]
    public void Lock_Should_Throw_When_UserAlreadyDisabled()
    {
        var user = CreateUser();
        user.Disable(ActorId);

        var act = () => user.Lock("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "USER_INVALID_TRANSITION");
    }

    [Fact]
    public void Unlock_Should_Throw_When_UserNotLocked()
    {
        var user = CreateUser();

        var act = () => user.Unlock(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "USER_INVALID_TRANSITION");
    }

    [Fact]
    public void ChangePassword_Should_UpdateHash_And_RaiseEvent()
    {
        var user = CreateUser();

        user.ChangePassword("N3wP@ssword!", _hasher, ActorId);

        user.VerifyPassword("N3wP@ssword!", _hasher).Should().BeTrue();
        user.DomainEvents.Should().Contain(e => e.GetType().Name == "UserPasswordChanged");
    }

    [Fact]
    public void RehashPassword_Should_UpdateHash_And_RaiseDistinctEvent_Without_TouchingLastPasswordChangedAt()
    {
        var user = CreateUser();
        var lastChangedBefore = user.LastPasswordChangedAt;
        user.ClearDomainEvents();

        user.RehashPassword("HASHED:upgraded", ActorId);

        user.PasswordHash.Should().Be("HASHED:upgraded");
        user.LastPasswordChangedAt.Should().Be(lastChangedBefore);
        user.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "UserPasswordRehashed");
        user.DomainEvents.Should().NotContain(e => e.GetType().Name == "UserPasswordChanged");
    }

    [Fact]
    public void AssignRole_Should_Throw_When_RoleAlreadyAssigned()
    {
        var user = CreateUser();

        var act = () => user.AssignRole(RoleId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ROLE_ALREADY_ASSIGNED");
    }

    [Fact]
    public void RemoveRole_Should_Throw_When_LastRole()
    {
        var user = CreateUser();

        var act = () => user.RemoveRole(RoleId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "USER_REQUIRES_ROLE");
    }

    [Fact]
    public void RemoveCompany_Should_Throw_When_LastCompany()
    {
        var user = CreateUser();

        var act = () => user.RemoveCompany(CompanyId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "USER_REQUIRES_COMPANY");
    }

    [Fact]
    public void AssignCompany_Should_ClearPreviousDefault_When_NewDefaultAssigned()
    {
        var user = CreateUser();
        var secondCompanyId = Guid.NewGuid();

        user.AssignCompany(secondCompanyId, isDefault: true, ActorId);

        user.Companies.Single(c => c.CompanyId == CompanyId).IsDefault.Should().BeFalse();
        user.Companies.Single(c => c.CompanyId == secondCompanyId).IsDefault.Should().BeTrue();
    }

    [Fact]
    public void Delete_Should_Throw_When_ActorIsSelf()
    {
        var user = CreateUser();

        var act = () => user.Delete(ActorId, actorIsSelf: true);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SELF_DELETE_FORBIDDEN");
    }

    [Fact]
    public void Delete_Should_SoftDelete_When_ActorIsNotSelf()
    {
        var user = CreateUser();
        var adminId = Guid.NewGuid();

        user.Delete(adminId, actorIsSelf: false);

        user.IsDeleted.Should().BeTrue();
        user.Status.Should().Be(UserStatus.Archived);
    }

    [Fact]
    public void RecordFailedLoginAttempt_Should_Increment_Below_Threshold_And_RaiseUserLoginAttemptFailed()
    {
        var user = CreateUser();
        user.ClearDomainEvents();

        user.RecordFailedLoginAttempt(maxAttempts: 5, lockoutDuration: TimeSpan.FromMinutes(15));

        user.FailedLoginAttempts.Should().Be(1);
        user.IsLockedOut().Should().BeFalse();
        user.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "UserLoginAttemptFailed");
        user.DomainEvents.Should().NotContain(e => e.GetType().Name == "UserAutoLocked");
    }

    [Fact]
    public void RecordFailedLoginAttempt_Should_Lock_And_ResetCounter_When_ThresholdReached()
    {
        var user = CreateUser();

        // 4 prior failures (threshold 5) ...
        for (var i = 0; i < 4; i++)
        {
            user.RecordFailedLoginAttempt(maxAttempts: 5, lockoutDuration: TimeSpan.FromMinutes(15));
        }
        user.ClearDomainEvents();

        // ... the 5th reaches the threshold and locks instead of just incrementing to 5.
        user.RecordFailedLoginAttempt(maxAttempts: 5, lockoutDuration: TimeSpan.FromMinutes(15));

        user.FailedLoginAttempts.Should().Be(0);
        user.LockedUntil.Should().NotBeNull();
        user.LockedUntil!.Value.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(5));
        user.IsLockedOut().Should().BeTrue();
        user.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "UserAutoLocked");
        user.DomainEvents.Should().NotContain(e => e.GetType().Name == "UserLoginAttemptFailed");
    }

    [Fact]
    public void IsLockedOut_Should_ReturnFalse_When_LockedUntilIsInThePast()
    {
        var user = CreateUser();
        user.RecordFailedLoginAttempt(maxAttempts: 1, lockoutDuration: TimeSpan.FromMinutes(-1));

        user.IsLockedOut().Should().BeFalse();
    }

    [Fact]
    public void IsLockedOut_Should_ReturnTrue_When_LockedUntilIsInTheFuture()
    {
        var user = CreateUser();
        user.RecordFailedLoginAttempt(maxAttempts: 1, lockoutDuration: TimeSpan.FromMinutes(1));

        user.IsLockedOut().Should().BeTrue();
    }

    [Fact]
    public void RecordLogin_Should_ClearFailedLoginAttempts_And_LockedUntil()
    {
        var user = CreateUser();
        user.RecordFailedLoginAttempt(maxAttempts: 5, lockoutDuration: TimeSpan.FromMinutes(15));
        user.RecordFailedLoginAttempt(maxAttempts: 5, lockoutDuration: TimeSpan.FromMinutes(15));
        user.FailedLoginAttempts.Should().Be(2);

        user.RecordLogin();

        user.FailedLoginAttempts.Should().Be(0);
        user.LockedUntil.Should().BeNull();
    }

    [Fact]
    public void IssueSession_And_FindActiveSession_Should_RoundTrip()
    {
        var user = CreateUser();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(7);

        user.IssueSession("hash-value", expiresAt);

        user.FindActiveSession("hash-value").Should().NotBeNull();
    }

    [Fact]
    public void RevokeSession_Should_MakeSessionInactive()
    {
        var user = CreateUser();
        var session = user.IssueSession("hash-value", DateTimeOffset.UtcNow.AddDays(7));

        user.RevokeSession(session.Id);

        user.FindActiveSession("hash-value").Should().BeNull();
    }

    [Fact]
    public void RevokeAllSessions_Should_RevokeEveryActiveSession_And_RaiseOneEventPerSession()
    {
        var user = CreateUser();
        user.IssueSession("hash-1", DateTimeOffset.UtcNow.AddDays(7));
        user.IssueSession("hash-2", DateTimeOffset.UtcNow.AddDays(7));
        user.IssueSession("hash-3", DateTimeOffset.UtcNow.AddDays(7));
        user.ClearDomainEvents();

        user.RevokeAllSessions();

        user.FindActiveSession("hash-1").Should().BeNull();
        user.FindActiveSession("hash-2").Should().BeNull();
        user.FindActiveSession("hash-3").Should().BeNull();
        user.DomainEvents.Should().HaveCount(3);
        user.DomainEvents.Should().OnlyContain(e => e.GetType().Name == "UserSessionRevoked");
    }

    [Fact]
    public void RevokeAllSessions_Should_LeaveAlreadyRevokedOrExpiredSessions_Untouched_And_RaiseNoEventForThem()
    {
        var user = CreateUser();
        var alreadyRevoked = user.IssueSession("hash-revoked", DateTimeOffset.UtcNow.AddDays(7));
        user.IssueSession("hash-expired", DateTimeOffset.UtcNow.AddDays(-1));
        var stillActive = user.IssueSession("hash-active", DateTimeOffset.UtcNow.AddDays(7));
        user.RevokeSession(alreadyRevoked.Id);
        user.ClearDomainEvents();

        user.RevokeAllSessions();

        user.FindActiveSession("hash-active").Should().BeNull();
        user.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "UserSessionRevoked");
        var revokedEvent = user.DomainEvents.Single();
        revokedEvent.Should().BeOfType<ERP.Modules.Identity.Domain.Users.Events.UserSessionRevoked>()
            .Which.SessionId.Should().Be(stillActive.Id);
    }

    [Fact]
    public void RevokeAllSessions_Should_BeIdempotent_And_RaiseNothing_When_NoActiveSessions()
    {
        var user = CreateUser();
        user.IssueSession("hash-1", DateTimeOffset.UtcNow.AddDays(7));
        user.RevokeAllSessions();
        user.ClearDomainEvents();

        var act = () => user.RevokeAllSessions();

        act.Should().NotThrow();
        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void RevokeAllSessions_Should_NotThrow_When_UserHasNoSessions()
    {
        var user = CreateUser();
        user.ClearDomainEvents();

        var act = () => user.RevokeAllSessions();

        act.Should().NotThrow();
        user.DomainEvents.Should().BeEmpty();
    }
}
