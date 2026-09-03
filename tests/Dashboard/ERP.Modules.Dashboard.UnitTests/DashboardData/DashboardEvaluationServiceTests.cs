using ERP.Modules.Dashboard.Application.DashboardData.Services;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Reporting.Application.Providers;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Dashboard.UnitTests.DashboardData;

public class DashboardEvaluationServiceTests
{
    private readonly DashboardEvaluationService _service = new();

    private static ReportDataResult SampleData() => new(
        ["Amount", "Status", "Category"],
        [
            new Dictionary<string, object?> { ["Amount"] = 10m, ["Status"] = "Completed", ["Category"] = "A" },
            new Dictionary<string, object?> { ["Amount"] = 20m, ["Status"] = "Failed", ["Category"] = "A" },
            new Dictionary<string, object?> { ["Amount"] = 30m, ["Status"] = "Completed", ["Category"] = "B" },
            new Dictionary<string, object?> { ["Amount"] = null, ["Status"] = "Pending", ["Category"] = "B" }
        ]);

    [Fact]
    public void EvaluateKpi_Sum_Should_SumNonNullValues() =>
        _service.EvaluateKpi(SampleData(), "Amount", KpiAggregation.Sum).Should().Be(60m);

    [Fact]
    public void EvaluateKpi_Count_Should_CountAllRows_RegardlessOfValueColumn() =>
        _service.EvaluateKpi(SampleData(), "Amount", KpiAggregation.Count).Should().Be(4m);

    [Fact]
    public void EvaluateKpi_Average_Should_AverageNonNullValues() =>
        _service.EvaluateKpi(SampleData(), "Amount", KpiAggregation.Average).Should().Be(20m);

    [Fact]
    public void EvaluateKpi_Min_Should_ReturnSmallestNonNullValue() =>
        _service.EvaluateKpi(SampleData(), "Amount", KpiAggregation.Min).Should().Be(10m);

    [Fact]
    public void EvaluateKpi_Max_Should_ReturnLargestNonNullValue() =>
        _service.EvaluateKpi(SampleData(), "Amount", KpiAggregation.Max).Should().Be(30m);

    [Fact]
    public void EvaluateKpi_Should_ReturnZero_When_NoRows()
    {
        var empty = new ReportDataResult(["Amount"], []);

        _service.EvaluateKpi(empty, "Amount", KpiAggregation.Sum).Should().Be(0m);
    }

    [Fact]
    public void EvaluateKpi_Should_ReturnZero_When_ColumnMissingFromEveryRow() =>
        _service.EvaluateKpi(SampleData(), "NonExistentColumn", KpiAggregation.Sum).Should().Be(0m);

    [Fact]
    public void ShapeChart_Should_MapLabelsAndSeries()
    {
        var chart = _service.ShapeChart(SampleData(), "Category", [("Amount", "Amount Series")]);

        chart.Labels.Should().Equal("A", "A", "B", "B");
        chart.Series.Should().ContainSingle();
        chart.Series[0].Name.Should().Be("Amount Series");
        chart.Series[0].Values.Should().Equal(10m, 20m, 30m, null);
    }

    [Fact]
    public void ShapeChart_Should_Support_MultipleSeries()
    {
        var chart = _service.ShapeChart(SampleData(), "Category", [("Amount", "Amount"), ("Amount", "Amount Again")]);

        chart.Series.Should().HaveCount(2);
    }

    [Fact]
    public void ShapeTable_Should_PassThroughColumnsAndRows()
    {
        var data = SampleData();

        var table = _service.ShapeTable(data);

        table.Columns.Should().BeSameAs(data.Columns);
        table.Rows.Should().BeSameAs(data.Rows);
    }

    [Fact]
    public void ComputeDeltaPercentage_Should_ReturnPercentageChange()
    {
        _service.ComputeDeltaPercentage(currentValue: 120m, priorPeriodValue: 100m).Should().Be(20m);
        _service.ComputeDeltaPercentage(currentValue: 80m, priorPeriodValue: 100m).Should().Be(-20m);
    }

    [Fact]
    public void ComputeDeltaPercentage_Should_ReturnNull_When_PriorValueIsNullOrZero()
    {
        _service.ComputeDeltaPercentage(100m, null).Should().BeNull();
        _service.ComputeDeltaPercentage(100m, 0m).Should().BeNull();
    }
}
