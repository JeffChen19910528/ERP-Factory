using ERP.Modules.Identity.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP.Modules.Identity.IntegrationTests;

/// <summary>
/// Covers the Phase 3.4 Argon2id migration: freshly-created hashes, backward compatibility with the
/// legacy PBKDF2 format, and the NeedsRehash signal that drives the transparent upgrade on login.
/// </summary>
public class Argon2idPasswordHasherTests
{
    private static readonly Argon2idOptions DefaultOptions = new()
    {
        MemorySize = 8_192,
        Iterations = 2,
        DegreeOfParallelism = 2
    };

    private static Argon2idPasswordHasher CreateHasher(Argon2idOptions? options = null) =>
        new(Options.Create(options ?? DefaultOptions));

    [Fact]
    public void Hash_Then_Verify_Should_Succeed_When_PasswordMatches()
    {
        var hasher = CreateHasher();
        var hash = hasher.Hash("P@ssw0rd123!");

        hash.Should().StartWith("$argon2id$");
        hasher.Verify("P@ssw0rd123!", hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_Should_Fail_When_PasswordDoesNotMatch()
    {
        var hasher = CreateHasher();
        var hash = hasher.Hash("P@ssw0rd123!");

        hasher.Verify("wrong-password", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_Should_Succeed_For_LegacyPbkdf2Hash()
    {
        var legacyHash = new Pbkdf2PasswordHasher().Hash("P@ssw0rd123!");
        var hasher = CreateHasher();

        hasher.Verify("P@ssw0rd123!", legacyHash).Should().BeTrue();
    }

    [Fact]
    public void Verify_Should_Fail_For_LegacyPbkdf2Hash_When_PasswordDoesNotMatch()
    {
        var legacyHash = new Pbkdf2PasswordHasher().Hash("P@ssw0rd123!");
        var hasher = CreateHasher();

        hasher.Verify("wrong-password", legacyHash).Should().BeFalse();
    }

    [Fact]
    public void Verify_Should_Succeed_When_HashWasCreatedUnderDifferentParameters()
    {
        var oldOptions = new Argon2idOptions { MemorySize = 8_192, Iterations = 2, DegreeOfParallelism = 1 };
        var oldHash = CreateHasher(oldOptions).Hash("P@ssw0rd123!");

        // Verified with a hasher configured with today's (different) parameters - must still work
        // because the parameters actually used are embedded in the hash itself.
        var currentHasher = CreateHasher(new Argon2idOptions { MemorySize = 16_384, Iterations = 3, DegreeOfParallelism = 4 });

        currentHasher.Verify("P@ssw0rd123!", oldHash).Should().BeTrue();
    }

    [Fact]
    public void NeedsRehash_Should_ReturnTrue_For_LegacyPbkdf2Hash()
    {
        var legacyHash = new Pbkdf2PasswordHasher().Hash("P@ssw0rd123!");
        var hasher = CreateHasher();

        hasher.NeedsRehash(legacyHash).Should().BeTrue();
    }

    [Fact]
    public void NeedsRehash_Should_ReturnFalse_For_FreshArgon2idHash_With_CurrentParameters()
    {
        var hasher = CreateHasher();
        var hash = hasher.Hash("P@ssw0rd123!");

        hasher.NeedsRehash(hash).Should().BeFalse();
    }

    [Fact]
    public void NeedsRehash_Should_ReturnTrue_When_EmbeddedParameters_DoNotMatch_CurrentConfiguration()
    {
        var oldOptions = new Argon2idOptions { MemorySize = 8_192, Iterations = 2, DegreeOfParallelism = 1 };
        var oldHash = CreateHasher(oldOptions).Hash("P@ssw0rd123!");

        var currentHasher = CreateHasher(new Argon2idOptions { MemorySize = 16_384, Iterations = 3, DegreeOfParallelism = 4 });

        currentHasher.NeedsRehash(oldHash).Should().BeTrue();
    }
}
