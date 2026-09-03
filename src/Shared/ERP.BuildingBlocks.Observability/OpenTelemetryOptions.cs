namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// OpenTelemetry exporter settings, bound from the "OpenTelemetry" configuration section. When
/// <see cref="OtlpEndpoint"/> is not configured, traces/metrics fall back to the console exporter so local
/// development never requires a running collector.
/// </summary>
public sealed class OpenTelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    /// <summary>Logical service name attached to every trace/metric/log as the <c>service.name</c> resource attribute.</summary>
    public string ServiceName { get; init; } = "ERP.WebHost";

    /// <summary>OTLP collector endpoint (e.g. "http://localhost:4317" for Jaeger's OTLP/gRPC receiver). Null/empty -> console exporter.</summary>
    public string? OtlpEndpoint { get; init; }
}
