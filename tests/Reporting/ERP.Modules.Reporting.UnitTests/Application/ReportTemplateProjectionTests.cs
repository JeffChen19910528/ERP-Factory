using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Application;

public class ReportTemplateProjectionTests
{
    private static ReportDataResult BuildData() => new(
        ["Name", "Amount"],
        [
            new Dictionary<string, object?> { ["Name"] = "Bravo", ["Amount"] = 20m },
            new Dictionary<string, object?> { ["Name"] = "Alpha", ["Amount"] = 10m }
        ]);

    [Fact]
    public void Project_Should_OrderColumnsByTemplateOrder_AndUseDisplayLabels()
    {
        var template = new ReportTemplate([
            new ReportTemplateColumn("Amount", "Total", 1),
            new ReportTemplateColumn("Name", "Item", 2)
        ]);

        var (headers, rows) = ReportTemplateProjection.Project(BuildData(), template);

        headers.Should().Equal("Total", "Item");
        rows.Should().HaveCount(2);
        rows[0].CellValues.Should().Equal("20", "Bravo");
    }

    [Fact]
    public void Project_Should_SortRows_When_SortByFieldSpecified()
    {
        var template = new ReportTemplate([new ReportTemplateColumn("Name", "Item", 1)], sortByField: "Name");

        var (_, rows) = ReportTemplateProjection.Project(BuildData(), template);

        rows.Select(r => r.CellValues[0]).Should().Equal("Alpha", "Bravo");
    }

    [Fact]
    public void Project_Should_ReturnEmptyString_When_CellValueMissing()
    {
        var template = new ReportTemplate([new ReportTemplateColumn("Missing", "Missing", 1)]);

        var (_, rows) = ReportTemplateProjection.Project(BuildData(), template);

        rows.Should().OnlyContain(r => r.CellValues[0] == string.Empty);
    }
}
