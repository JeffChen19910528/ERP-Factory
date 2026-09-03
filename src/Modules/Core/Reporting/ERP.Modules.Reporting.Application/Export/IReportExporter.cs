using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Application.Export;

/// <summary>
/// One implementation per ReportOutputFormat (Csv/Excel/Pdf). Every implementation consumes the same
/// generic ReportDataResult + ReportTemplate - no per-format business logic (grouping/sorting/formatting
/// rules) leaks outside this seam, and no provider/module-specific code exists in any exporter.
/// </summary>
public interface IReportExporter
{
    ReportOutputFormat Format { get; }

    Task<byte[]> ExportAsync(ReportDataResult data, ReportTemplate template, string reportTitle, CancellationToken cancellationToken = default);
}

/// <summary>Resolves the IReportExporter registered for a given format.</summary>
public interface IReportExporterRegistry
{
    IReportExporter Get(ReportOutputFormat format);
}

public sealed class ReportExporterRegistry(IEnumerable<IReportExporter> exporters) : IReportExporterRegistry
{
    public IReportExporter Get(ReportOutputFormat format) =>
        exporters.FirstOrDefault(e => e.Format == format)
        ?? throw new InvalidOperationException($"No IReportExporter is registered for format '{format}'.");
}
