namespace ERP.Modules.Identity.Infrastructure.Security;

/// <summary>
/// Binds the "Identity:Argon2id" configuration section (security-standard.md: "Argon2id preferred").
/// Parameters are configuration-driven per PRODUCT.md's "Configuration before Customization" principle -
/// never hardcoded. Mirrors ERP.BuildingBlocks.Security.RateLimiting.RateLimitingOptions's binding pattern.
/// Defaults are OWASP's second recommended configuration (for less time-constrained environments):
/// m=65536 (64 MiB), t=3, p=4. Changing these values only affects newly created/rehashed hashes -
/// every hash embeds the parameters it was created with, so existing hashes remain verifiable
/// (see Argon2idPasswordHasher.Verify) and are transparently upgraded via NeedsRehash on next login.
/// </summary>
public sealed class Argon2idOptions
{
    public const string SectionName = "Identity:Argon2id";

    /// <summary>Memory cost in KB. OWASP default: 65536 (64 MiB).</summary>
    public int MemorySize { get; init; } = 65_536;

    /// <summary>Number of passes over the memory. OWASP default: 3.</summary>
    public int Iterations { get; init; } = 3;

    /// <summary>Degree of parallelism (lanes/threads). OWASP default: 4.</summary>
    public int DegreeOfParallelism { get; init; } = 4;
}
