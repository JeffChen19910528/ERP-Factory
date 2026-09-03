using ERP.Modules.Identity.Domain.Users;

namespace ERP.Modules.Identity.UnitTests.Domain;

/// <summary>Deterministic fake for Domain-layer tests - never used outside tests.</summary>
public sealed class TestPasswordHasher : IPasswordHasher
{
    public string Hash(string plainTextPassword) => $"HASHED:{plainTextPassword}";

    public bool Verify(string plainTextPassword, string passwordHash) => passwordHash == $"HASHED:{plainTextPassword}";

    public bool NeedsRehash(string passwordHash) => !passwordHash.StartsWith("HASHED:", StringComparison.Ordinal);
}
