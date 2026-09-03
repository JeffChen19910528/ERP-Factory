using ERP.Modules.Identity.Application.Authentication.Logout;
using ERP.Modules.Identity.Application.Authentication.LogoutAllSessions;
using ERP.Modules.Identity.Application.Authentication.RefreshToken;
using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.Modules.Identity.Infrastructure.Persistence;
using ERP.Modules.Identity.Infrastructure.Persistence.Repositories;
using ERP.Modules.Identity.Infrastructure.Security;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ERP.Modules.Identity.IntegrationTests;

/// <summary>
/// End-to-end coverage for docs/specifications/usecases/core/TokenRevocation.md against a real
/// (SQLite-backed) `IdentityDbContext` - mirrors <see cref="LoginLockoutIntegrationTests"/>'s/
/// <see cref="LoginRehashIntegrationTests"/>'s own style exactly. Uses a simple, deterministic
/// "hash = raw token" <see cref="IAuthTokenIssuer"/> stub so a session's stored
/// <c>RefreshTokenHash</c> can be asserted against directly, the same way
/// <see cref="RefreshTokenCommandHandler"/> itself only ever deals in hashes.
/// </summary>
public class LogoutIntegrationTests : IDisposable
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
    public async Task Logout_Should_RevokeMatchingSession_And_SubsequentRefreshFails()
    {
        var repository = new UserRepository(_factory.Context);
        var user = SeedUser();
        // The stubbed IAuthTokenIssuer.HashRefreshToken is the identity function ("hash = raw token"),
        // so a session seeded with hash "raw-token-1" is exactly what Logout("raw-token-1") looks up.
        user.IssueSession("raw-token-1", DateTimeOffset.UtcNow.AddDays(7));
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tokenIssuer = CreateTokenIssuer();
        var currentUser = CreateCurrentUser(user.Id);
        var logoutHandler = new LogoutCommandHandler(repository, tokenIssuer, CreateUnitOfWork(), currentUser);

        await logoutHandler.Handle(new LogoutCommand("raw-token-1"), default);

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(user.Id);
        reloaded!.FindActiveSession("raw-token-1").Should().BeNull();

        // A subsequent Refresh with the same (now-revoked) token must fail.
        _factory.Context.ChangeTracker.Clear();
        var refreshHandler = CreateRefreshHandler(repository, tokenIssuer);
        var act = () => refreshHandler.Handle(new RefreshTokenCommand("raw-token-1"), default);
        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_REFRESH_TOKEN");
    }

    [Fact]
    public async Task Logout_Should_SucceedAsNoOp_When_TokenIsUnknownOrAlreadyRevoked()
    {
        var repository = new UserRepository(_factory.Context);
        var user = SeedUser();
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tokenIssuer = CreateTokenIssuer();
        var currentUser = CreateCurrentUser(user.Id);
        var logoutHandler = new LogoutCommandHandler(repository, tokenIssuer, CreateUnitOfWork(), currentUser);

        var act = () => logoutHandler.Handle(new LogoutCommand("never-issued-token"), default);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task LogoutAllSessions_Should_RevokeEverySessionForTheCallingUser_And_LeaveOtherUsersSessionsUntouched()
    {
        var repository = new UserRepository(_factory.Context);

        var userA = SeedUser("user.a");
        userA.IssueSession("a-token-1", DateTimeOffset.UtcNow.AddDays(7));
        userA.IssueSession("a-token-2", DateTimeOffset.UtcNow.AddDays(7));
        userA.IssueSession("a-token-3", DateTimeOffset.UtcNow.AddDays(7));

        var userB = SeedUser("user.b");
        userB.IssueSession("b-token-1", DateTimeOffset.UtcNow.AddDays(7));

        repository.Add(userA);
        repository.Add(userB);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tokenIssuer = CreateTokenIssuer();
        var currentUser = CreateCurrentUser(userA.Id);
        var handler = new LogoutAllSessionsCommandHandler(repository, CreateUnitOfWork(), currentUser);

        await handler.Handle(new LogoutAllSessionsCommand(), default);

        _factory.Context.ChangeTracker.Clear();
        var reloadedA = await repository.GetByIdAsync(userA.Id);
        reloadedA!.FindActiveSession("a-token-1").Should().BeNull();
        reloadedA.FindActiveSession("a-token-2").Should().BeNull();
        reloadedA.FindActiveSession("a-token-3").Should().BeNull();

        // Cross-user isolation - user B's own session must remain untouched.
        var reloadedB = await repository.GetByIdAsync(userB.Id);
        reloadedB!.FindActiveSession("b-token-1").Should().NotBeNull();

        // Every one of userA's revoked refresh tokens must subsequently fail to Refresh.
        var refreshHandler = CreateRefreshHandler(repository, tokenIssuer);
        foreach (var rawToken in new[] { "a-token-1", "a-token-2", "a-token-3" })
        {
            _factory.Context.ChangeTracker.Clear();
            var act = () => refreshHandler.Handle(new RefreshTokenCommand(rawToken), default);
            (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "INVALID_REFRESH_TOKEN");
        }
    }

    private User SeedUser(string userName = "logout.user")
    {
        var user = User.Create(
            TenantId, userName, "Logout User", $"{userName}@example.com", CorrectPassword, CompanyId, Guid.NewGuid(), _passwordHasher, Guid.NewGuid());
        user.ClearDomainEvents();
        return user;
    }

    /// <summary>Deterministic "hash = raw token" stub - lets a session seeded with e.g. "a-token-1" be
    /// revoked/looked-up by the identical raw token in these tests.</summary>
    private static IAuthTokenIssuer CreateTokenIssuer()
    {
        var tokenIssuer = new Mock<IAuthTokenIssuer>();
        tokenIssuer.Setup(t => t.HashRefreshToken(It.IsAny<string>())).Returns((string raw) => raw);
        tokenIssuer.Setup(t => t.IssueTokens(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(new IssuedTokenResult("access", DateTimeOffset.UtcNow.AddMinutes(15), "new-refresh-token", DateTimeOffset.UtcNow.AddDays(7)));
        return tokenIssuer.Object;
    }

    private static ICurrentUserContext CreateCurrentUser(Guid userId)
    {
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(userId);
        return currentUser.Object;
    }

    private IdentityUnitOfWork CreateUnitOfWork() => new(_factory.Context, Mock.Of<IPublisher>());

    private RefreshTokenCommandHandler CreateRefreshHandler(UserRepository repository, IAuthTokenIssuer tokenIssuer)
    {
        var permissionResolver = new Mock<IUserPermissionResolver>();
        permissionResolver.Setup(r => r.ResolveAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync((IReadOnlyCollection<string>)[]);

        return new RefreshTokenCommandHandler(repository, tokenIssuer, permissionResolver.Object, CreateUnitOfWork());
    }

    public void Dispose() => _factory.Dispose();
}
