using System.Globalization;
using System.Security.Cryptography;
using ERP.Modules.Identity.Domain.Users;
using Konscious.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace ERP.Modules.Identity.Infrastructure.Security;

/// <summary>
/// Argon2id salted adaptive hash (security-standard.md's preferred password hashing algorithm).
/// Parameters (memory/iterations/parallelism) are configuration-driven via <see cref="Argon2idOptions"/>
/// - never hardcoded (PRODUCT.md "Configuration before Customization"). Every hash is a self-describing,
/// PHC-string-like encoding that embeds the parameters it was created with
/// ($argon2id$m={memory},t={iterations},p={parallelism}$salt$hash, base64url-free/standard base64), so a
/// hash created under old parameters keeps verifying correctly even after <see cref="Argon2idOptions"/>
/// defaults change later - only <see cref="NeedsRehash"/> flags it for transparent upgrade.
///
/// Backward compatible with the legacy PBKDF2-HMACSHA256 format ({iterations}.{salt}.{hash}) this module
/// used before this migration (see <see cref="Pbkdf2PasswordHasher"/>): existing stored hashes keep
/// verifying, and are transparently upgraded to Argon2id on the user's next successful login
/// (LoginCommandHandler + User.RehashPassword) - no forced password reset.
/// </summary>
public sealed class Argon2idPasswordHasher(IOptions<Argon2idOptions> options) : IPasswordHasher
{
    private const string Prefix = "$argon2id$";
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly Pbkdf2PasswordHasher _legacyHasher = new();

    public string Hash(string plainTextPassword)
    {
        var parameters = options.Value;
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = ComputeHash(plainTextPassword, salt, parameters.MemorySize, parameters.Iterations, parameters.DegreeOfParallelism, HashSize);

        return Encode(parameters.MemorySize, parameters.Iterations, parameters.DegreeOfParallelism, salt, hash);
    }

    public bool Verify(string plainTextPassword, string passwordHash)
    {
        if (passwordHash.StartsWith(Prefix, StringComparison.Ordinal))
        {
            if (!TryDecode(passwordHash, out var memorySize, out var iterations, out var parallelism, out var salt, out var expectedHash))
            {
                return false;
            }

            var actualHash = ComputeHash(plainTextPassword, salt, memorySize, iterations, parallelism, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        return _legacyHasher.Verify(plainTextPassword, passwordHash);
    }

    public bool NeedsRehash(string passwordHash)
    {
        if (!passwordHash.StartsWith(Prefix, StringComparison.Ordinal))
        {
            // Legacy PBKDF2 format (or anything unrecognized) - always upgrade on next login.
            return true;
        }

        if (!TryDecode(passwordHash, out var memorySize, out var iterations, out var parallelism, out _, out _))
        {
            return true;
        }

        var current = options.Value;
        return memorySize != current.MemorySize
            || iterations != current.Iterations
            || parallelism != current.DegreeOfParallelism;
    }

    private static byte[] ComputeHash(string plainTextPassword, byte[] salt, int memorySize, int iterations, int degreeOfParallelism, int hashSize)
    {
        using var argon2 = new Argon2id(System.Text.Encoding.UTF8.GetBytes(plainTextPassword))
        {
            Salt = salt,
            DegreeOfParallelism = degreeOfParallelism,
            MemorySize = memorySize,
            Iterations = iterations
        };

        return argon2.GetBytes(hashSize);
    }

    private static string Encode(int memorySize, int iterations, int degreeOfParallelism, byte[] salt, byte[] hash) =>
        $"{Prefix}m={memorySize.ToString(CultureInfo.InvariantCulture)},t={iterations.ToString(CultureInfo.InvariantCulture)},p={degreeOfParallelism.ToString(CultureInfo.InvariantCulture)}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

    private static bool TryDecode(string passwordHash, out int memorySize, out int iterations, out int parallelism, out byte[] salt, out byte[] hash)
    {
        memorySize = 0;
        iterations = 0;
        parallelism = 0;
        salt = [];
        hash = [];

        // Format: $argon2id$m={mem},t={iter},p={par}${salt}${hash}
        var body = passwordHash[Prefix.Length..];
        var segments = body.Split('$');
        if (segments.Length != 3)
        {
            return false;
        }

        var parameterSegments = segments[0].Split(',');
        if (parameterSegments.Length != 3)
        {
            return false;
        }

        if (!TryParseParameter(parameterSegments[0], "m=", out memorySize)
            || !TryParseParameter(parameterSegments[1], "t=", out iterations)
            || !TryParseParameter(parameterSegments[2], "p=", out parallelism))
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(segments[1]);
            hash = Convert.FromBase64String(segments[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        return true;
    }

    private static bool TryParseParameter(string segment, string expectedKey, out int value)
    {
        value = 0;
        if (!segment.StartsWith(expectedKey, StringComparison.Ordinal))
        {
            return false;
        }

        return int.TryParse(segment.AsSpan(expectedKey.Length), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
