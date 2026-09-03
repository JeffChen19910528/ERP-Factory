namespace ERP.BuildingBlocks.Security.Jwt;

/// <summary>
/// Bound from configuration section "Jwt". Secrets (SigningKey) must come from environment
/// variables/secret manager, never hardcoded (security-standard.md).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Issuer { get; set; }

    public required string Audience { get; set; }

    public required string SigningKey { get; set; }

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;
}
