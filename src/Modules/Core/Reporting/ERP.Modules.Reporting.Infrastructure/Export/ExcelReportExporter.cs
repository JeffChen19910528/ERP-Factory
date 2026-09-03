using ClosedXML.Excel;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Infrastructure.Export;

/// <summary>
/// ClosedXML (MIT licensed) - chosen over EPPlus, whose 5.x+ releases require a paid commercial license
/// for for-profit use (Polyform Noncommercial), which is unacceptable for a commercially distributed ERP
/// platform. ClosedXML has no such restriction.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    public ReportOutputFormat Format => ReportOutputFormat.Excel;

    public Task<byte[]> ExportAsync(ReportDataResult data, ReportTemplate template, string reportTitle, CancellationToken cancellationToken = default)
    {
        var (headers, rows) = ReportTemplateProjection.Project(data, template);

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(SanitizeSheetName(reportTitle));

        for (var column = 0; column < headers.Count; column++)
        {
            var cell = worksheet.Cell(1, column + 1);
            cell.Value = headers[column];
            cell.Style.Font.Bold = true;
        }

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            for (var column = 0; column < row.CellValues.Count; column++)
            {
                worksheet.Cell(rowIndex + 2, column + 1).Value = row.CellValues[column];
            }
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return Task.FromResult(stream.ToArray());
    }

    private static string SanitizeSheetName(string name)
    {
        var invalidChars = new[] { '\\', '/', '?', '*', '[', ']', ':' };
        var sanitized = new string(name.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());
        return sanitized.Length > 31 ? sanitized[..31] : (sanitized.Length == 0 ? "Report" : sanitized);
    }
}
