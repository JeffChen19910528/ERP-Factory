using ClosedXML.Excel;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Infrastructure.Export;
using FluentAssertions;
using PdfSharpCore.Pdf.IO;
using Xunit;

namespace ERP.Modules.Reporting.IntegrationTests;

/// <summary>Verifies each of the three IReportExporter implementations produces well-formed, non-empty output for the same generic ReportDataResult + ReportTemplate - not just "didn't throw".</summary>
public class ExportersTests
{
    private static readonly ReportDataResult Data = new(
        ["ActorName", "Action"],
        [
            new Dictionary<string, object?> { ["ActorName"] = "Alice", ["Action"] = "Create" },
            new Dictionary<string, object?> { ["ActorName"] = "Bob", ["Action"] = "Update" }
        ]);

    private static readonly ReportTemplate Template = new([
        new ReportTemplateColumn("ActorName", "Actor", 1),
        new ReportTemplateColumn("Action", "Action", 2)
    ]);

    [Fact]
    public async Task CsvReportExporter_Should_ProduceExactExpectedContent()
    {
        var exporter = new CsvReportExporter();

        var bytes = await exporter.ExportAsync(Data, Template, "Audit Report");
        var text = System.Text.Encoding.UTF8.GetString(bytes);

        text.Should().Be("Actor,Action\r\nAlice,Create\r\nBob,Update\r\n");
    }

    [Fact]
    public async Task CsvReportExporter_Should_QuoteFieldsContainingComma()
    {
        var data = new ReportDataResult(["ActorName"], [new Dictionary<string, object?> { ["ActorName"] = "Smith, John" }]);
        var template = new ReportTemplate([new ReportTemplateColumn("ActorName", "Actor", 1)]);
        var exporter = new CsvReportExporter();

        var bytes = await exporter.ExportAsync(data, template, "Report");
        var text = System.Text.Encoding.UTF8.GetString(bytes);

        text.Should().Contain("\"Smith, John\"");
    }

    [Fact]
    public async Task ExcelReportExporter_Should_ProduceValidNonEmptyWorkbook()
    {
        var exporter = new ExcelReportExporter();

        var bytes = await exporter.ExportAsync(Data, Template, "Audit Report");

        bytes.Should().NotBeEmpty();

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.First();

        worksheet.Cell(1, 1).GetString().Should().Be("Actor");
        worksheet.Cell(2, 1).GetString().Should().Be("Alice");
        worksheet.Cell(3, 2).GetString().Should().Be("Update");
    }

    [Fact]
    public async Task PdfReportExporter_Should_ProduceValidNonEmptyPdf_WithAtLeastOnePage()
    {
        var exporter = new PdfReportExporter();

        var bytes = await exporter.ExportAsync(Data, Template, "Audit Report");

        bytes.Should().NotBeEmpty();

        using var stream = new MemoryStream(bytes);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.ReadOnly);

        document.PageCount.Should().BeGreaterThanOrEqualTo(1);
    }
}
