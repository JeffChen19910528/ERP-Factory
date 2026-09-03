namespace ERP.Modules.Identity.Domain.Users;

/// <summary>
/// Domain service contract implemented in Infrastructure. Passwords are never stored as plaintext
/// (security-standard.md / database-standard.md) - the Aggregate only ever sees the resulting hash.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string plainTextPassword);

    bool Verify(string plainTextPassword, string passwordHash);

    /// <summary>
    /// True when <paramref name="passwordHash"/> should be transparently upgraded on next successful
    /// login: it is in a legacy/superseded format, or it is in the current format but was created with
    /// parameters weaker than what is currently configured. Never forces a password reset - the caller
    /// re-hashes the plaintext password the user just authenticated with (see User.RehashPassword).
    /// </summary>
    bool NeedsRehash(string passwordHash);
}
