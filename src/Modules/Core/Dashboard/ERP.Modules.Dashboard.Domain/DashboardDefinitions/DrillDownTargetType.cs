namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>What a widget's Drill-Down Navigation points at. Modeled as data on the widget, never as
/// per-widget hardcoded navigation logic - the frontend resolves this into an actual route.</summary>
public enum DrillDownTargetType
{
    None = 0,
    ReportDefinition = 1,
    DashboardDefinition = 2
}
