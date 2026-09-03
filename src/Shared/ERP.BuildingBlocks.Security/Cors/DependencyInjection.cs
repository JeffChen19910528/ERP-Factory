using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Security.Cors;

/// <summary>
/// Registers a named CORS policy built from an explicit origin allow-list
/// (security-standard.md CORS: "Whitelist origins. No wildcard in production.").
/// The frontend sends its JWT via an `Authorization: Bearer` header (frontend/src/api/http.ts),
/// not cookies, so the policy intentionally omits AllowCredentials().
/// </summary>
public static class DependencyInjection
{
    /// <summary>Named policy applied via app.UseCors(PolicyName).</summary>
    public const string PolicyName = "erp-cors";

    private static readonly string[] AllowedMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public static IServiceCollection AddErpCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(corsOptions =>
        {
            corsOptions.AddPolicy(PolicyName, policyBuilder =>
            {
                // WithOrigins([]) matches no origin - a safe, explicit deny-by-default when
                // Cors:AllowedOrigins is unset, rather than falling back to AllowAnyOrigin.
                policyBuilder
                    .WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .WithMethods(AllowedMethods);
            });
        });

        return services;
    }
}
