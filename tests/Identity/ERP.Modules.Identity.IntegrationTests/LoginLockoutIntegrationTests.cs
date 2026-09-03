using ERP.Modules.Identity.Application.Authentication.Login;
using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.Modules.Identity.Infrastructure.Persistence;
using ERP.Modules.Identity.Infrastructure.Persistence.Repositories;
using ERP.Modules.Identity.Infrastructure.Security;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ERP.Modules.Identity.IntegrationTests;

/// <summary>
/// End-to-end coverage for the account-lockout mechanism per
/// docs/specifications/usecases/core/AccountLockout.md, against a real (SQLite-backed) `IdentityDbContext` -
/// mirrors <see cref="LoginRehashIntegrationTests"/>'s own style exactly.
/// </summary>
public class LoginLockoutIntegrationTests : IDisposable
{
    private readonly IdentityDbContextFactory _factory = new();
    private readonly Argon2idPasswordHasher _passwordHasher = new(Options.Create(new Argon2idOptions
    {
        MemorySize = 8_192,
        Iterations = 2,
        DegreeOfParallelism = 2
    }));

    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private const string CorrectPassword = "P@ssw0rd123!";

    [Fact]
    public async Task Login_Should_LockAccount_When_RepeatedWrongPasswordAttemptsReachThreshold()
    {
        var user = SeedUser();
        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository, maxFailedAttempts: 3, lockoutDurationMinutes: 15);

        // First 2 wrong attempts stay below the threshold (3) and just increment.
        for (var i = 0; i < 2; i++)
        {
            var act = () => handler.Handle(new LoginCommand(TenantId, "lockout.user", "wrong-password"), default);
            (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
        }

        _factory.Context.ChangeTracker.Clear();
        var afterTwoFailures = await repository.GetByUserNameAsync(TenantId, "lockout.user");
        afterTwoFailures!.FailedLoginAttempts.Should().Be(2);
        afterTwoFailures.IsLockedOut().Should().BeFalse();
        _factory.Context.ChangeTracker.Clear();

        // The 3rd wrong attempt reaches the threshold and locks the account instead.
        var lockingAct = () => handler.Handle(new LoginCommand(TenantId, "lockout.user", "wrong-password"), default);
        (await lockingAct.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_CREDENTIALS");

        _factory.Context.ChangeTracker.Clear();
        var locked = await repository.GetByUserNameAsync(TenantId, "lockout.user");
        locked!.IsLockedOut().Should().BeTrue();
        locked.FailedLoginAttempts.Should().Be(0);
    }

    [Fact]
    public async Task Login_Should_Reject_LockedAccount_Even_With_CorrectPassword()
    {
        var user = SeedUser();
        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository, maxFailedAttempts: 1, lockoutDurationMinutes: 15);

        // A single wrong attempt with maxFailedAttempts=1 immediately locks the account.
        var lockingAct = () => handler.Handle(new LoginCommand(TenantId, "lockout.user", "wrong-password"), default);
        await lockingAct.Should().ThrowAsync<DomainException>();
        _factory.Context.ChangeTracker.Clear();

        // Even the correct password is rejected while locked out - and with a distinct error code from
        // INVALID_CREDENTIALS (account-lockout spec Business Rule 4/6).
        var act = () => handler.Handle(new LoginCommand(TenantId, "lockout.user", CorrectPassword), default);
        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "ACCOUNT_TEMPORARILY_LOCKED");
    }

    [Fact]
    public async Task Login_Should_Succeed_And_ClearLockoutState_When_LockoutWindowHasElapsed()
    {
        var user = SeedUser();
        // Simulate an already-expired lockout window directly, rather than sleeping in the test.
        user.RecordFailedLoginAttempt(1, TimeSpan.FromMinutes(-15));
        user.IsLockedOut().Should().BeFalse();

        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository, maxFailedAttempts: 5, lockoutDurationMinutes: 15);
        var result = await handler.Handle(new LoginCommand(TenantId, "lockout.user", CorrectPassword), default);

        result.AccessToken.Should().Be("access");

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByUserNameAsync(TenantId, "lockout.user");
        reloaded!.FailedLoginAttempts.Should().Be(0);
        reloaded.LockedUntil.Should().BeNull();
    }

    private User SeedUser(string userName = "lockout.user")
    {
        var user = User.Create(
            TenantId, userName, "Lockout User", $"{userName}@example.com", CorrectPassword, CompanyId, Guid.NewGuid(), _passwordHasher, Guid.NewGuid());
        user.ClearDomainEvents();
        return user;
    }

    private LoginCommandHandler CreateHandler(UserRepository repository, int maxFailedAttempts, int lockoutDurationMinutes)
    {
        var tokenIssuer = new Mock<IAuthTokenIssuer>();
        tokenIssuer.Setup(t => t.IssueTokens(It.IsAny<Guid>(), It.IsAny<string>(), TenantId, CompanyId, It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(new IssuedTokenResult("access", DateTimeOffset.UtcNow.AddMinutes(15), "refresh", DateTimeOffset.UtcNow.AddDays(7)));
        tokenIssuer.Setup(t => t.HashRefreshToken(It.IsAny<string>())).Returns("refresh-hash");

        var permissionResolver = new Mock<IUserPermissionResolver>();
        permissionResolver.Setup(r => r.ResolveAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync((IReadOnlyCollection<string>)[]);

        var unitOfWork = new IdentityUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
        var accountLockoutOptions = Options.Create(new AccountLockoutOptions
        {
            MaxFailedAttempts = maxFailedAttempts,
            LockoutDurationMinutes = lockoutDurationMinutes
        });

        return new LoginCommandHandler(repository, _passwordHasher, tokenIssuer.Object, permissionResolver.Object, unitOfWork, accountLockoutOptions);
    }

    public void Dispose() => _factory.Dispose();
}
