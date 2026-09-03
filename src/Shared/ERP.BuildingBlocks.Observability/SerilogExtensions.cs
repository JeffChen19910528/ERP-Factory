using Serilog;
using Serilog.Enrichers.Span;
using Serilog.Formatting.Compact;

namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// Structured-logging enrichment shared across the Host's Serilog pipeline: machine name, environment name,
/// and OpenTelemetry trace/span correlation (via <c>Serilog.Enrichers.Span</c>, which reads
/// <see cref="System.Diagnostics.Activity.Current"/> - the same Activity OpenTelemetry's instrumentation
/// populates - so a log line and a trace can be cross-referenced by TraceId). Optionally emits
/// CLEF/compact-JSON instead of plain text, controlled by <c>Logging:JsonConsole</c>.
/// </summary>
public static class SerilogExtensions
{
    public static LoggerConfiguration AddErpEnrichers(
        this LoggerConfiguration loggerConfiguration,
        string environmentName,
        bool useJsonConsole)
    {
        loggerConfiguration
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .Enrich.WithSpan()
            .Enrich.WithProperty("Environment", environmentName);

        return useJsonConsole
            ? loggerConfiguration.WriteTo.Console(new CompactJsonFormatter())
            : loggerConfiguration.WriteTo.Console();
    }
}
