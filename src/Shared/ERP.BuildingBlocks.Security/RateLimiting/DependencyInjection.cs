using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using ERP.BuildingBlocks.Api.Responses;
using ERP.SharedKernel.Context;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Security.RateLimiting;

/// <summary>
/// Registers ASP.NET Core's built-in rate limiter (security-standard.md: "Rate Limiting: Required").
/// A global policy protects the whole API; a stricter named "auth" policy is applied to the
/// Login/Refresh endpoints via [EnableRateLimiting("auth")] (brute-force/credential-stuffing mitigation).
/// </summary>
public static class DependencyInjection
{
    /// <summary>Named policy for authentication endpoints. Apply via [EnableRateLimiting(AuthPolicyName)].</summary>
    public const string AuthPolicyName = "auth";

    public static IServiceCollection AddErpRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var rateLimitingSection = configuration.GetSection(RateLimitingOptions.SectionName);
        services.Configure<RateLimitingOptions>(rateLimitingSection);
        var options = rateLimitingSection.Get<RateLimitingOptions>()
            ?? throw new InvalidOperationException("RateLimiting configuration section is missing.");

        services.AddRateLimiter(limiterOptions =>
        {
            // Global: one partition per authenticated user (falling back to caller IP for anonymous
            // requests), so one busy user cannot starve capacity from every other caller.
            limiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    ResolveGlobalPartitionKey(httpContext),
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = options.Global.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.Global.WindowSeconds),
                        SegmentsPerWindow = 4,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            // Auth: always partitioned by caller IP (pre-authentication, there is no user id yet).
            limiterOptions.AddPolicy(AuthPolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ResolveIpAddress(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.Auth.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.Auth.WindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            limiterOptions.OnRejected = async (context, cancellationToken) =>
            {
                var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                    ? (int)Math.Ceiling(retryAfter.TotalSeconds)
                    : options.Global.WindowSeconds;

                context.HttpContext.Response.Headers.RetryAfter =
                    retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";

                // Mirrors ExceptionHandlingMiddleware's envelope, so every error response (thrown
                // exception or rejected-by-middleware) has the same shape for API consumers.
                var body = new ApiErrorResponse
                {
                    ErrorCode = "RATE_LIMIT_EXCEEDED",
                    Message = "Too many requests. Please try again later.",
                    TraceId = context.HttpContext.TraceIdentifier
                };

                await context.HttpContext.Response.WriteAsync(
                    JsonSerializer.Serialize(body, SerializerOptions), cancellationToken);
            };
        });

        return services;
    }

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private static string ResolveGlobalPartitionKey(HttpContext httpContext)
    {
        var currentUser = httpContext.RequestServices.GetService<ICurrentUserContext>();
        return currentUser is { IsAuthenticated: true } && currentUser.UserId != Guid.Empty
            ? $"user:{currentUser.UserId}"
            : $"ip:{ResolveIpAddress(httpContext)}";
    }

    private static string ResolveIpAddress(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
