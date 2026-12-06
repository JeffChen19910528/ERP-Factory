using System.Text;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Security.Context;
using ERP.BuildingBlocks.Security.Jwt;
using ERP.SharedKernel.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ERP.BuildingBlocks.Security;

public static class DependencyInjection
{
    private const int MinimumSigningKeyBytes = 32;

    /// <param name="allowEphemeralDevelopmentKey">When true (Development only), a missing/placeholder/short
    /// signing key is replaced by a random per-process key instead of failing startup. In every other
    /// environment such a key is rejected, so a publicly-known placeholder can never sign production tokens.</param>
    public static IServiceCollection AddErpSecurity(
        this IServiceCollection services, IConfiguration configuration, bool allowEphemeralDevelopmentKey = false)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        services.Configure<JwtOptions>(jwtSection);
        var jwtOptions = jwtSection.Get<JwtOptions>()
            ?? throw new InvalidOperationException("Jwt configuration section is missing.");

        if (!IsAcceptableSigningKey(jwtOptions.SigningKey))
        {
            if (!allowEphemeralDevelopmentKey)
            {
                throw new InvalidOperationException(
                    $"Jwt:SigningKey must be a real secret of at least {MinimumSigningKeyBytes} bytes supplied via environment/secret manager " +
                    "(the checked-in placeholder is not accepted).");
            }

            jwtOptions.SigningKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
            var ephemeralKey = jwtOptions.SigningKey;
            services.PostConfigure<JwtOptions>(options => options.SigningKey = ephemeralKey);
        }

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(bearerOptions =>
            {
                bearerOptions.RequireHttpsMetadata = true;
                bearerOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddAuthorization();

        return services;
    }

    private static bool IsAcceptableSigningKey(string? key) =>
        !string.IsNullOrWhiteSpace(key)
        && Encoding.UTF8.GetByteCount(key) >= MinimumSigningKeyBytes
        && !key.StartsWith("REPLACE_WITH", StringComparison.OrdinalIgnoreCase);
}
