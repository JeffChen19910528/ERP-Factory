namespace ERP.BuildingBlocks.Security.RateLimiting;

/// <summary>
/// Binds the "RateLimiting" configuration section (security-standard.md: "Rate Limiting: Required").
/// Limits are configuration-driven per PRODUCT.md's "Configuration before Customization" principle -
/// never hardcoded.
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Applies to every request (partitioned by authenticated user id, falling back to caller IP).</summary>
    public RateLimitPolicyOptions Global { get; init; } = new();

    /// <summary>Stricter policy for authentication endpoints (login/refresh), partitioned by caller IP.</summary>
    public RateLimitPolicyOptions Auth { get; init; } = new();
}

/// <summary>A single sliding/fixed-window rate limit: N requests per window.</summary>
public sealed class RateLimitPolicyOptions
{
    public int PermitLimit { get; init; }

    public int WindowSeconds { get; init; }
}
