using ERP.Modules.Identity.Application.Authentication.Login;
using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.Modules.Identity.Infrastructure.Persistence;
using ERP.Modules.Identity.Infrastructure.Persistence.Repositories;
using ERP.Modules.Identity.Infrastructure.Security;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ERP.Modules.Identity.IntegrationTests;

/// <summary>
/// End-to-end coverage for the Phase 3.4 Argon2id migration's transparent rehash-on-login: a user
/// seeded with a legacy PBKDF2 hash must both (a) log in successfully with their existing password and
/// (b) end up with an Argon2id-format hash persisted afterward, with no forced password reset.
/// </summary>
public class LoginRehashIntegrationTests : IDisposable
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

    [Fact]
    public async Task Login_Should_UpgradeLegacyPbkdf2Hash_ToArgon2id_When_CredentialsAreValid()
    {
        // Seed a user the same way this module did before the Argon2id migration: a raw legacy
        // PBKDF2-format stored hash, exactly as an existing production user would have.
        var legacyHash = new Pbkdf2PasswordHasher().Hash("P@ssw0rd123!");
        var user = SeedLegacyUser(legacyHash);

        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository);
        var result = await handler.Handle(new LoginCommand(TenantId, "legacy.user", "P@ssw0rd123!"), default);

        result.AccessToken.Should().Be("access");

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(user.Id);

        reloaded.Should().NotBeNull();
        reloaded!.PasswordHash.Should().StartWith("$argon2id$");
        reloaded.PasswordHash.Should().NotBe(legacyHash);

        // The upgraded hash must still verify with the same password the user just logged in with.
        _passwordHasher.Verify("P@ssw0rd123!", reloaded.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task Login_Should_Throw_When_LegacyHashPasswordIsWrong()
    {
        var legacyHash = new Pbkdf2PasswordHasher().Hash("P@ssw0rd123!");
        var user = SeedLegacyUser(legacyHash);

        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository);
        var act = () => handler.Handle(new LoginCommand(TenantId, "legacy.user", "wrong-password"), default);

        await act.Should().ThrowAsync<ERP.SharedKernel.Exceptions.DomainException>();
    }

    [Fact]
    public async Task Login_Should_NotChangeHash_When_AlreadyArgon2id_With_CurrentParameters()
    {
        var freshHash = _passwordHasher.Hash("P@ssw0rd123!");
        var user = SeedLegacyUser(freshHash, userName: "modern.user");

        var repository = new UserRepository(_factory.Context);
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var handler = CreateHandler(repository);
        await handler.Handle(new LoginCommand(TenantId, "modern.user", "P@ssw0rd123!"), default);

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(user.Id);

        reloaded!.PasswordHash.Should().Be(freshHash);
    }

    private static User SeedLegacyUser(string passwordHash, string userName = "legacy.user")
    {
        // User.Create always hashes via IPasswordHasher, so a legacy hash is injected directly the
        // same way EF materializes an existing row - via the private constructor path is not
        // accessible from tests, so create via Create() then overwrite PasswordHash through reflection
        // is avoided in favor of the domain's own RehashPassword-free legacy shape: construct through
        // Create() with a throwaway hasher, then force the exact legacy hash the test needs.
        var throwawayHasher = new PassthroughHasher();
        var user = User.Create(TenantId, userName, "Legacy User", $"{userName}@example.com", "placeholder", CompanyId, Guid.NewGuid(), throwawayHasher, Guid.NewGuid());
        user.RehashPassword(passwordHash, user.Id);
        user.ClearDomainEvents();
        return user;
    }

    private LoginCommandHandler CreateHandler(UserRepository repository)
    {
        var tokenIssuer = new Mock<IAuthTokenIssuer>();
        tokenIssuer.Setup(t => t.IssueTokens(It.IsAny<Guid>(), It.IsAny<string>(), TenantId, CompanyId, It.IsAny<IReadOnlyCollection<string>>()))
            .Returns(new IssuedTokenResult("access", DateTimeOffset.UtcNow.AddMinutes(15), "refresh", DateTimeOffset.UtcNow.AddDays(7)));
        tokenIssuer.Setup(t => t.HashRefreshToken(It.IsAny<string>())).Returns("refresh-hash");

        var permissionResolver = new Mock<IUserPermissionResolver>();
        permissionResolver.Setup(r => r.ResolveAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync((IReadOnlyCollection<string>)[]);

        var unitOfWork = new IdentityUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
        var accountLockoutOptions = Options.Create(new AccountLockoutOptions { MaxFailedAttempts = 5, LockoutDurationMinutes = 15 });

        return new LoginCommandHandler(repository, _passwordHasher, tokenIssuer.Object, permissionResolver.Object, unitOfWork, accountLockoutOptions);
    }

    public void Dispose() => _factory.Dispose();

    /// <summary>Never used to verify - only satisfies User.Create's Hash() call during test seeding.</summary>
    private sealed class PassthroughHasher : IPasswordHasher
    {
        public string Hash(string plainTextPassword) => $"SEED:{plainTextPassword}";
        public bool Verify(string plainTextPassword, string passwordHash) => passwordHash == $"SEED:{plainTextPassword}";
        public bool NeedsRehash(string passwordHash) => true;
    }
}
