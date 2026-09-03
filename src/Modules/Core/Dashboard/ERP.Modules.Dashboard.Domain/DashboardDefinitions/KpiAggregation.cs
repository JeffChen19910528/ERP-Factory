namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>
/// How a KpiCard widget collapses its provider's tabular result down to one scalar value. The aggregation
/// itself is performed by the Dashboard Framework's own DashboardEvaluationService (Application layer) at
/// render time - the provider stays a generic tabular data source and never pre-aggregates on its own.
/// </summary>
public enum KpiAggregation
{
    Sum = 0,
    Count = 1,
    Average = 2,
    Min = 3,
    Max = 4
}
