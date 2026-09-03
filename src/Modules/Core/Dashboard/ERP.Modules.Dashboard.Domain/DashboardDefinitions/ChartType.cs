namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>Applies only when WidgetType is Chart; null/unused otherwise.</summary>
public enum ChartType
{
    Line = 0,
    Bar = 1,
    Pie = 2,
    Donut = 3
}
