namespace ERP.Modules.Identity.Application.Contracts;

/// <summary>
/// Binds the "Identity:AccountLockout" configuration section (docs/specifications/usecases/core/AccountLockout.md
/// Business Rule 7). Thresholds are configuration-driven per PRODUCT.md's "Configuration before Customization"
/// principle - never hardcoded. Mirrors ERP.BuildingBlocks.Security.RateLimiting.RateLimitingOptions's and
/// this module's own Argon2idOptions's binding pattern exactly.
/// Lives in the Application layer (not Infrastructure, unlike Argon2idOptions) because
/// <c>LoginCommandHandler</c> itself - not an Infrastructure adapter - is the consumer;
/// Infrastructure's DependencyInjection.cs still owns the actual `services.Configure&lt;T&gt;` binding,
/// consistent with Clean Architecture's inward-only dependency rule (Application must never reference
/// Infrastructure).
/// </summary>
public sealed class AccountLockoutOptions
{
    public const string SectionName = "Identity:AccountLockout";

    /// <summary>Consecutive failed login attempts that trigger a temporary lockout. Default 5.</summary>
    public int MaxFailedAttempts { get; init; } = 5;

    /// <summary>How long an account stays locked out once <see cref="MaxFailedAttempts"/> is reached. Default 15 minutes.</summary>
    public int LockoutDurationMinutes { get; init; } = 15;
}
