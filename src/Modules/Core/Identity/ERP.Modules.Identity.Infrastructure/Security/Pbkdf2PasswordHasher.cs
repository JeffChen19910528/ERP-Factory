using System.Security.Cryptography;

namespace ERP.Modules.Identity.Infrastructure.Security;

/// <summary>
/// PBKDF2-HMACSHA256 salted adaptive hash (600k iterations, NIST SP 800-63B compliant).
/// Formerly this module's live <see cref="Domain.Users.IPasswordHasher"/> implementation (Phase 1
/// deviation, since closed - see module README). Superseded by <see cref="Argon2idPasswordHasher"/>
/// (security-standard.md's preferred algorithm) and no longer registered in DI. Kept only as a
/// legacy-verification-only dependency: existing users' passwords stored in this format before the
/// Argon2id migration must keep verifying correctly (never invalidated), so
/// <see cref="Argon2idPasswordHasher"/> composes this class for its PBKDF2 fallback path instead of
/// duplicating the hashing math. Do not use this class to hash new passwords.
/// </summary>
public sealed class Pbkdf2PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 600_000;
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    public string Hash(string plainTextPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(plainTextPassword, salt, Iterations, Algorithm, HashSize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string plainTextPassword, string passwordHash)
    {
        var parts = passwordHash.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[1]);
        var expectedHash = Convert.FromBase64String(parts[2]);

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(plainTextPassword, salt, iterations, Algorithm, expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
