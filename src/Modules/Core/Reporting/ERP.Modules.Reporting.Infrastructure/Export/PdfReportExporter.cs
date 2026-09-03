using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;

namespace ERP.Modules.Reporting.Infrastructure.Export;

/// <summary>
/// PDF export uses PdfSharpCore (MIT licensed), not QuestPDF: QuestPDF switched, in its actively
/// maintained releases, to a dual Community/Commercial license that requires a paid commercial license
/// once an adopting company's annual revenue exceeds a fixed threshold - unacceptable for a platform meant
/// to be sold to "medium and large enterprises" per CLAUDE.md, some of which will exceed that threshold.
/// PdfSharpCore has no such revenue-gated clause, so it is the safer default for a commercial ERP.
///
/// Rendering is a plain paginated grid: fixed-width columns, a bold header row repeated on every page.
/// This is intentionally simple - no charts/rich layout - matching the "no per-format business logic"
/// design goal (all layout intelligence lives in ReportTemplateProjection, shared by every exporter).
/// </summary>
public sealed class PdfReportExporter : IReportExporter
{
    private const double PageMargin = 36;
    private const double RowHeight = 18;
    private const double HeaderHeight = 22;

    public ReportOutputFormat Format => ReportOutputFormat.Pdf;

    public Task<byte[]> ExportAsync(ReportDataResult data, ReportTemplate template, string reportTitle, CancellationToken cancellationToken = default)
    {
        var (headers, rows) = ReportTemplateProjection.Project(data, template);

        using var document = new PdfDocument();
        var headerFont = new XFont("Arial", 9, XFontStyle.Bold);
        var cellFont = new XFont("Arial", 8, XFontStyle.Regular);
        var titleFont = new XFont("Arial", 14, XFontStyle.Bold);

        var page = document.AddPage();
        var graphics = XGraphics.FromPdfPage(page);
        var columnWidth = (page.Width - (2 * PageMargin)) / Math.Max(headers.Count, 1);

        double y = PageMargin;
        graphics.DrawString(reportTitle, titleFont, XBrushes.Black, new XPoint(PageMargin, y));
        y += 24;

        DrawHeaderRow(graphics, headers, headerFont, columnWidth, y);
        y += HeaderHeight;

        foreach (var row in rows)
        {
            if (y + RowHeight > page.Height - PageMargin)
            {
                page = document.AddPage();
                graphics = XGraphics.FromPdfPage(page);
                y = PageMargin;
                DrawHeaderRow(graphics, headers, headerFont, columnWidth, y);
                y += HeaderHeight;
            }

            for (var column = 0; column < row.CellValues.Count; column++)
            {
                graphics.DrawString(row.CellValues[column], cellFont, XBrushes.Black, new XPoint(PageMargin + (column * columnWidth), y));
            }

            y += RowHeight;
        }

        using var stream = new MemoryStream();
        document.Save(stream);
        return Task.FromResult(stream.ToArray());
    }

    private static void DrawHeaderRow(XGraphics graphics, IReadOnlyList<string> headers, XFont font, double columnWidth, double y)
    {
        for (var column = 0; column < headers.Count; column++)
        {
            graphics.DrawString(headers[column], font, XBrushes.Black, new XPoint(PageMargin + (column * columnWidth), y));
        }
    }
}
