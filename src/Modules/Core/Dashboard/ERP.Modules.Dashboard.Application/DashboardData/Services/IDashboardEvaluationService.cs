using ERP.Modules.Dashboard.Application.DashboardData.Dtos;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Reporting.Application.Providers;

namespace ERP.Modules.Dashboard.Application.DashboardData.Services;

/// <summary>
/// Pure, no-I/O shaping of a provider's generic <c>ReportDataResult</c> into a widget's render-ready
/// payload. Providers themselves stay generic tabular data sources (per Reporting Engine's own design) -
/// all KPI aggregation math and chart column-mapping happens here, in the Dashboard Framework, never in a
/// provider implementation.
/// </summary>
public interface IDashboardEvaluationService
{
    /// <summary>Collapses a provider's tabular result down to one scalar value per the widget's declared Aggregation.</summary>
    decimal EvaluateKpi(ReportDataResult data, string valueColumn, KpiAggregation aggregation);

    /// <summary>Shapes a provider's tabular result into label/series arrays per the widget's LabelColumn/SeriesColumns column mapping.</summary>
    ChartWidgetDataDto ShapeChart(ReportDataResult data, string labelColumn, IReadOnlyList<(string ColumnName, string SeriesLabel)> seriesColumns);

    /// <summary>Passes a provider's tabular result through as-is for a Table widget.</summary>
    TableWidgetDataDto ShapeTable(ReportDataResult data);

    /// <summary>Percentage change from a prior-period value to a current value; null when the prior value is zero or absent (division-by-zero is undefined, not "0%").</summary>
    decimal? ComputeDeltaPercentage(decimal currentValue, decimal? priorPeriodValue);
}

public sealed class DashboardEvaluationService : IDashboardEvaluationService
{
    public decimal EvaluateKpi(ReportDataResult data, string valueColumn, KpiAggregation aggregation)
    {
        if (aggregation == KpiAggregation.Count)
        {
            return data.Rows.Count;
        }

        var values = data.Rows
            .Select(row => row.TryGetValue(valueColumn, out var raw) ? ToDecimal(raw) : null)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();

        if (values.Count == 0)
        {
            return 0m;
        }

        return aggregation switch
        {
            KpiAggregation.Sum => values.Sum(),
            KpiAggregation.Average => values.Average(),
            KpiAggregation.Min => values.Min(),
            KpiAggregation.Max => values.Max(),
            _ => values.Sum()
        };
    }

    public ChartWidgetDataDto ShapeChart(ReportDataResult data, string labelColumn, IReadOnlyList<(string ColumnName, string SeriesLabel)> seriesColumns)
    {
        var labels = data.Rows
            .Select(row => row.TryGetValue(labelColumn, out var raw) ? raw?.ToString() ?? string.Empty : string.Empty)
            .ToList();

        var series = seriesColumns
            .Select(column => new ChartSeriesDto(
                column.SeriesLabel,
                data.Rows.Select(row => row.TryGetValue(column.ColumnName, out var raw) ? ToDecimal(raw) : null).ToList()))
            .ToList();

        return new ChartWidgetDataDto(labels, series);
    }

    public TableWidgetDataDto ShapeTable(ReportDataResult data) => new(data.Columns, data.Rows);

    public decimal? ComputeDeltaPercentage(decimal currentValue, decimal? priorPeriodValue)
    {
        if (priorPeriodValue is null or 0m)
        {
            return null;
        }

        return Math.Round((currentValue - priorPeriodValue.Value) / priorPeriodValue.Value * 100m, 2);
    }

    private static decimal? ToDecimal(object? raw) => raw switch
    {
        null => null,
        decimal d => d,
        int i => i,
        long l => l,
        double dd => (decimal)dd,
        float f => (decimal)f,
        string s when decimal.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var parsed) => parsed,
        _ => null
    };
}
