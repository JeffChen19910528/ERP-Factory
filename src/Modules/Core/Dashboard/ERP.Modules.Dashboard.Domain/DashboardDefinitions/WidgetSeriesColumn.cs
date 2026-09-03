using ERP.SharedKernel.Domain;

namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>Owned child entity - one numeric provider column plotted as a Chart widget's value series
/// (a chart may plot more than one series against the same label axis, e.g. "Completed" and "Failed"
/// counts over the same date). Order controls series/legend ordering.</summary>
public sealed class WidgetSeriesColumn : Entity<Guid>
{
    public Guid DashboardWidgetId { get; private set; }

    public string ColumnName { get; private set; } = null!;

    public string SeriesLabel { get; private set; } = null!;

    public int Order { get; private set; }

    private WidgetSeriesColumn()
    {
    }

    internal WidgetSeriesColumn(Guid dashboardWidgetId, string columnName, string seriesLabel, int order)
        : base(Guid.NewGuid())
    {
        DashboardWidgetId = dashboardWidgetId;
        ColumnName = columnName;
        SeriesLabel = seriesLabel;
        Order = order;
    }
}
