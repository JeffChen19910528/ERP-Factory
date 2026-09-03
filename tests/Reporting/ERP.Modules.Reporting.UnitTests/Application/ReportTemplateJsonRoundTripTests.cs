using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Application;

/// <summary>Verifies the ReportTemplate <-> JSON column round-trip used by ReportDefinitionConfiguration (database-standard.md's JSON-for-metadata exception).</summary>
public class ReportTemplateJsonRoundTripTests
{
    [Fact]
    public void Converter_Should_RoundTrip_ColumnsGroupingAndSort()
    {
        var template = new ReportTemplate(
            [
                new ReportTemplateColumn("ActorName", "Actor", 1, format: null),
                new ReportTemplateColumn("OccurredAt", "When", 2, format: "yyyy-MM-dd")
            ],
            groupByFields: ["ModuleName"],
            sortByField: "OccurredAt",
            sortDescending: true);

        var converter = new ReportTemplateValueConverter();
        var json = (string)converter.ConvertToProvider(template)!;
        var roundTripped = (ReportTemplate)converter.ConvertFromProvider(json)!;

        roundTripped.Columns.Should().HaveCount(2);
        roundTripped.Columns.Should().Contain(c => c.FieldName == "OccurredAt" && c.Format == "yyyy-MM-dd" && c.Order == 2);
        roundTripped.GroupByFields.Should().Equal("ModuleName");
        roundTripped.SortByField.Should().Be("OccurredAt");
        roundTripped.SortDescending.Should().BeTrue();
    }

    [Fact]
    public void Converter_Should_RoundTrip_EmptyTemplate()
    {
        var template = new ReportTemplate([]);

        var converter = new ReportTemplateValueConverter();
        var json = (string)converter.ConvertToProvider(template)!;
        var roundTripped = (ReportTemplate)converter.ConvertFromProvider(json)!;

        roundTripped.Columns.Should().BeEmpty();
        roundTripped.GroupByFields.Should().BeEmpty();
        roundTripped.SortByField.Should().BeNull();
    }
}
