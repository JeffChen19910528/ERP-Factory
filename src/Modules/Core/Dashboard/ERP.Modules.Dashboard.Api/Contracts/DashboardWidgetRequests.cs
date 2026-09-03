using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.AddDashboardWidget;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;

namespace ERP.Modules.Dashboard.Api.Contracts;

public sealed record AddDashboardWidgetRequest(
    WidgetType WidgetType,
    string Title,
    string ProviderKey,
    string? ValueColumn,
    KpiAggregation? Aggregation,
    bool ComparePriorPeriod,
    ChartType? ChartType,
    string? LabelColumn,
    int Row,
    int Column,
    int Width,
    int Height,
    int? RefreshIntervalSeconds,
    DrillDownTargetType DrillDownTargetType,
    Guid? DrillDownTargetId,
    IReadOnlyCollection<WidgetParameterValueInput> ParameterValues,
    IReadOnlyCollection<WidgetSeriesColumnInput> SeriesColumns);

public sealed record UpdateDashboardWidgetRequest(
    WidgetType WidgetType,
    string Title,
    string ProviderKey,
    string? ValueColumn,
    KpiAggregation? Aggregation,
    bool ComparePriorPeriod,
    ChartType? ChartType,
    string? LabelColumn,
    int? RefreshIntervalSeconds,
    DrillDownTargetType DrillDownTargetType,
    Guid? DrillDownTargetId,
    IReadOnlyCollection<WidgetParameterValueInput> ParameterValues,
    IReadOnlyCollection<WidgetSeriesColumnInput> SeriesColumns);

public sealed record RepositionDashboardWidgetRequest(int Row, int Column, int Width, int Height);
