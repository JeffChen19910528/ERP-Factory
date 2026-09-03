using ERP.BuildingBlocks.Api.Middleware;
using ERP.BuildingBlocks.Security.Cors;
using ERP.BuildingBlocks.Security.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ERP.WebHost.SecurityHardeningTests;

/// <summary>
/// Boots a minimal pipeline wiring only the three Phase 3.4 Security Hardening pieces (rate
/// limiting, CORS, security headers) via TestServer - not the full ERP.WebHost Program (which
/// requires a live SQL Server/RabbitMQ/Redis and composes all 25 modules), so these tests exercise
/// the exact DI/middleware code Program.cs wires without needing live infrastructure.
/// Middleware order mirrors Program.cs exactly (ExceptionHandling -> SecurityHeaders -> routing ->
/// CORS -> RateLimiter -> endpoints).
/// </summary>
public static class TestHostFactory
{
    public const string AllowedOrigin = "https://allowed.erp-factory.test";

    public static async Task<TestServer> CreateAsync(
        int authPermitLimit = 3,
        int authWindowSeconds = 60,
        int globalPermitLimit = 1000,
        int globalWindowSeconds = 60,
        string[]? allowedOrigins = null)
    {
        allowedOrigins ??= [AllowedOrigin];

        var configurationData = new Dictionary<string, string?>
        {
            ["RateLimiting:Global:PermitLimit"] = globalPermitLimit.ToString(),
            ["RateLimiting:Global:WindowSeconds"] = globalWindowSeconds.ToString(),
            ["RateLimiting:Auth:PermitLimit"] = authPermitLimit.ToString(),
            ["RateLimiting:Auth:WindowSeconds"] = authWindowSeconds.ToString()
        };

        for (var index = 0; index < allowedOrigins.Length; index++)
        {
            configurationData[$"Cors:AllowedOrigins:{index}"] = allowedOrigins[index];
        }

        var hostBuilder = new HostBuilder()
            .ConfigureWebHost(webHostBuilder =>
            {
                webHostBuilder.UseTestServer();
                webHostBuilder.ConfigureAppConfiguration(configurationBuilder =>
                    configurationBuilder.AddInMemoryCollection(configurationData));

                webHostBuilder.ConfigureServices((context, services) =>
                {
                    services.AddRouting();
                    services.AddErpRateLimiting(context.Configuration);
                    services.AddErpCors(context.Configuration);
                });

                webHostBuilder.Configure(app =>
                {
                    app.UseMiddleware<ExceptionHandlingMiddleware>();
                    app.UseMiddleware<SecurityHeadersMiddleware>();

                    app.UseRouting();

                    app.UseCors(ERP.BuildingBlocks.Security.Cors.DependencyInjection.PolicyName);

                    app.UseRateLimiter();

                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/api/v1/ping", () => Results.Ok("pong"));

                        endpoints.MapPost("/api/v1/core/auth/login", () => Results.Ok("authenticated"))
                            .RequireRateLimiting(ERP.BuildingBlocks.Security.RateLimiting.DependencyInjection.AuthPolicyName);
                    });
                });
            });

        var host = await hostBuilder.StartAsync();
        return host.GetTestServer();
    }
}
