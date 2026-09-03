namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>The three widget shapes the Dashboard Framework knows how to render. Every widget's raw data
/// always comes from the same generic tabular <c>ReportDataResult</c> a registered IReportDataProvider
/// returns (reused from Reporting Engine) - WidgetType only determines how that tabular result is shaped
/// by DashboardEvaluationService, never how it is fetched.</summary>
public enum WidgetType
{
    KpiCard = 0,
    Chart = 1,
    Table = 2
}
