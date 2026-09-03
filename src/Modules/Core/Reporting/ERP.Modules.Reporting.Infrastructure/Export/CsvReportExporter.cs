using System.Text;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Infrastructure.Export;

/// <summary>Plain CSV - no library needed. RFC 4180 field quoting (quotes doubled, fields containing comma/quote/newline wrapped in quotes).</summary>
public sealed class CsvReportExporter : IReportExporter
{
    public ReportOutputFormat Format => ReportOutputFormat.Csv;

    public Task<byte[]> ExportAsync(ReportDataResult data, ReportTemplate template, string reportTitle, CancellationToken cancellationToken = default)
    {
        var (headers, rows) = ReportTemplateProjection.Project(data, template);

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', headers.Select(Escape)));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(',', row.CellValues.Select(Escape)));
        }

        return Task.FromResult(Encoding.UTF8.GetBytes(builder.ToString()));
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\n', '\r']) < 0)
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
