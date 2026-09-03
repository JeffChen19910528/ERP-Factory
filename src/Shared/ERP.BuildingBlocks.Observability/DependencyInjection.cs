using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// Composition-root extension wiring distributed tracing and metrics, matching the
/// <c>AddErpSecurity</c>/<c>AddErpMessaging</c>/<c>AddErpCaching</c> naming convention used by every other
/// shared building block. Instruments ASP.NET Core, outbound HttpClient calls, and EF Core. Exports via OTLP
/// when <c>OpenTelemetry:OtlpEndpoint</c> is configured, otherwise falls back to the console exporter so
/// local development never requires a running collector.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddErpObservability(this IServiceCollection services, IConfiguration configuration)
    {
        var optionsSection = configuration.GetSection(OpenTelemetryOptions.SectionName);
        services.Configure<OpenTelemetryOptions>(optionsSection);
        var options = optionsSection.Get<OpenTelemetryOptions>() ?? new OpenTelemetryOptions();

        var hasOtlpEndpoint = !string.IsNullOrWhiteSpace(options.OtlpEndpoint);

        services.AddOpenTelemetry()
            .ConfigureResource(resourceBuilder => resourceBuilder.AddService(options.ServiceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation();

                if (hasOtlpEndpoint)
                {
                    tracing.AddOtlpExporter(otlp => otlp.Endpoint = new Uri(options.OtlpEndpoint!));
                }
                else
                {
                    tracing.AddConsoleExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddPrometheusExporter();

                if (hasOtlpEndpoint)
                {
                    metrics.AddOtlpExporter(otlp => otlp.Endpoint = new Uri(options.OtlpEndpoint!));
                }
            });

        return services;
    }
}
