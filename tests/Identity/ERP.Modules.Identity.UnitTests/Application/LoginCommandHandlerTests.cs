using ERP.Modules.Identity.Application.Authentication.Login;
using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ERP.Modules.Identity.UnitTests.Application;

public class LoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IAuthTokenIssuer> _tokenIssuer = new();
    private readonly Mock<IUserPermissionResolver> _permissionResolver = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly IPasswordHasher _passwordHasher = new Domain.TestPasswordHasher();
    private readonly IOptions<AccountLockoutOptions> _accountLockoutOptions =
        Options.Create(new AccountLockoutOptions { MaxFailedAttempts = 5, LockoutDurationMinutes = 15 });

    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private User CreateActiveUser() => User.Create(
        TenantId, "john.doe", "John Doe", "john@example.com", "P@ssw0rd123!", CompanyId, Guid.NewGuid(), _passwordHasher, Guid.NewGuid());

    private LoginCommandHandler CreateHandler() => new(
        _userRepository.Object, _passwordHasher, _tokenIssuer.Object, _permissionResolver.Object, _unitOfWork.Object, _accountLockoutOptions);

    [Fact]
    public async Task Handle_Should_IssueTokens_When_CredentialsAreValid()
    {
        var user = CreateActiveUser();
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);
        _permissionResolver.Setup(r => r.ResolveAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync((IReadOnlyCollection<string>)["Sales.Order.Read"]);
        _tokenIssuer.Setup(t => t.IssueTokens(user.Id, user.UserName, TenantId, CompanyId, It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(new IssuedTokenResult("access", DateTimeOffset.UtcNow.AddMinutes(15), "refresh", DateTimeOffset.UtcNow.AddDays(7)));
        _tokenIssuer.Setup(t => t.HashRefreshToken("refresh")).Returns("refresh-hash");

        var handler = CreateHandler();
        var result = await handler.Handle(new LoginCommand(TenantId, "john.doe", "P@ssw0rd123!"), default);

        result.AccessToken.Should().Be("access");
        user.FindActiveSession("refresh-hash").Should().NotBeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_UserDoesNotExist()
    {
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "ghost", default)).ReturnsAsync((User?)null);

        var handler = CreateHandler();
        var act = () => handler.Handle(new LoginCommand(TenantId, "ghost", "whatever"), default);

        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Handle_Should_Throw_When_PasswordIsWrong()
    {
        var user = CreateActiveUser();
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);

        var handler = CreateHandler();
        var act = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "wrong-password"), default);

        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Handle_Should_PersistFailedAttempt_When_PasswordIsWrong()
    {
        // Account-lockout spec Business Rule 5: a failed attempt must be persisted even though the
        // request ultimately throws, otherwise lockout could never trigger.
        var user = CreateActiveUser();
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);

        var handler = CreateHandler();
        var act = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "wrong-password"), default);

        await act.Should().ThrowAsync<DomainException>();

        user.FailedLoginAttempts.Should().Be(1);
        _userRepository.Verify(r => r.Update(user), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_LockAccount_When_MaxFailedAttemptsReached()
    {
        var user = CreateActiveUser();
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);
        var handler = CreateHandler();

        // 4 prior failures (threshold 5) below the lockout threshold ...
        for (var i = 0; i < 4; i++)
        {
            var actBelow = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "wrong-password"), default);
            (await actBelow.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
        }

        // ... the 5th wrong password locks the account instead of just incrementing further.
        var actLock = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "wrong-password"), default);
        (await actLock.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");

        user.IsLockedOut().Should().BeTrue();
        user.FailedLoginAttempts.Should().Be(0);

        // A locked account rejects even the correct password with ACCOUNT_TEMPORARILY_LOCKED, without
        // ever reaching password verification (Business Rule 4).
        var actLocked = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "P@ssw0rd123!"), default);
        (await actLocked.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "ACCOUNT_TEMPORARILY_LOCKED");
    }

    [Fact]
    public async Task Handle_Should_Throw_When_UserDoesNotExist_And_NotRecordAnyLockoutState()
    {
        // Business Rule 6: a nonexistent username still throws the exact same INVALID_CREDENTIALS with
        // no new behavior - there is no aggregate to record a failed attempt against.
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "ghost", default)).ReturnsAsync((User?)null);

        var handler = CreateHandler();
        var act = () => handler.Handle(new LoginCommand(TenantId, "ghost", "whatever"), default);

        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
        _userRepository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_RehashPassword_When_PasswordHasherSignalsNeedsRehash()
    {
        // Simulates a legacy-format stored hash: VerifyPassword succeeds, but NeedsRehash reports
        // the format/parameters are stale, so login must transparently upgrade it in the same
        // transaction (Phase 3.4: legacy PBKDF2 -> Argon2id migration), without a forced reset.
        var rehashingHasher = new AlwaysNeedsRehashPasswordHasher();
        var user = User.Create(
            TenantId, "john.doe", "John Doe", "john@example.com", "P@ssw0rd123!", CompanyId, Guid.NewGuid(), rehashingHasher, Guid.NewGuid());
        var originalHash = user.PasswordHash;

        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);
        _permissionResolver.Setup(r => r.ResolveAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync((IReadOnlyCollection<string>)["Sales.Order.Read"]);
        _tokenIssuer.Setup(t => t.IssueTokens(user.Id, user.UserName, TenantId, CompanyId, It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(new IssuedTokenResult("access", DateTimeOffset.UtcNow.AddMinutes(15), "refresh", DateTimeOffset.UtcNow.AddDays(7)));
        _tokenIssuer.Setup(t => t.HashRefreshToken("refresh")).Returns("refresh-hash");

        var handler = new LoginCommandHandler(
            _userRepository.Object, rehashingHasher, _tokenIssuer.Object, _permissionResolver.Object, _unitOfWork.Object, _accountLockoutOptions);
        await handler.Handle(new LoginCommand(TenantId, "john.doe", "P@ssw0rd123!"), default);

        user.PasswordHash.Should().NotBe(originalHash);
        user.DomainEvents.Should().Contain(e => e.GetType().Name == "UserPasswordRehashed");
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_UserIsLocked()
    {
        var user = CreateActiveUser();
        user.Lock("too many attempts", Guid.NewGuid());
        _userRepository.Setup(r => r.GetByUserNameAsync(TenantId, "john.doe", default)).ReturnsAsync(user);

        var handler = CreateHandler();
        var act = () => handler.Handle(new LoginCommand(TenantId, "john.doe", "P@ssw0rd123!"), default);

        await act.Should().ThrowAsync<DomainException>();
    }

    /// <summary>Deterministic fake that always reports the stored hash needs upgrading - never used
    /// outside tests. Mirrors <see cref="Domain.TestPasswordHasher"/>'s Hash/Verify scheme.</summary>
    private sealed class AlwaysNeedsRehashPasswordHasher : IPasswordHasher
    {
        public string Hash(string plainTextPassword) => $"HASHED:{plainTextPassword}:{Guid.NewGuid()}";

        public bool Verify(string plainTextPassword, string passwordHash) =>
            passwordHash.StartsWith($"HASHED:{plainTextPassword}", StringComparison.Ordinal);

        public bool NeedsRehash(string passwordHash) => true;
    }
}
