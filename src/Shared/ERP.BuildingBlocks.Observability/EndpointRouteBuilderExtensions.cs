using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// Maps the Prometheus scrape endpoint (default route: <c>/metrics</c>) exposed by
/// <c>OpenTelemetry.Exporter.Prometheus.AspNetCore</c>, wrapped so <c>Program.cs</c> only needs to know this
/// module's own namespace, matching the composition-root pattern of every other <c>AddErp*</c>/<c>MapErp*</c> extension.
/// </summary>
public static class EndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapErpObservability(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPrometheusScrapingEndpoint();
        return endpoints;
    }
}
