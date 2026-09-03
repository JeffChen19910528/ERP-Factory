namespace ERP.Modules.Dashboard.Application.DashboardData.Dtos;

public sealed record KpiWidgetDataDto(decimal Value, decimal? PriorPeriodValue, decimal? DeltaPercentage);

public sealed record ChartSeriesDto(string Name, IReadOnlyList<decimal?> Values);

public sealed record ChartWidgetDataDto(IReadOnlyList<string> Labels, IReadOnlyList<ChartSeriesDto> Series);

public sealed record TableWidgetDataDto(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows);

/// <summary>
/// One widget's render-ready payload. Exactly one of Kpi/Chart/Table is populated, matching the owning
/// widget's WidgetType - the frontend's DashboardRenderer switches on WidgetType to decide which one to
/// read, never has to guess the shape.
/// </summary>
public sealed record WidgetDataDto(
    Guid WidgetId,
    string WidgetType,
    string Title,
    int Row,
    int Column,
    int Width,
    int Height,
    int? RefreshIntervalSeconds,
    string DrillDownTargetType,
    Guid? DrillDownTargetId,
    KpiWidgetDataDto? Kpi,
    ChartWidgetDataDto? Chart,
    TableWidgetDataDto? Table,
    string? ErrorMessage);

public sealed record DashboardDataDto(
    Guid DashboardDefinitionId,
    string Code,
    string Name,
    DateTimeOffset EvaluatedAt,
    IReadOnlyList<WidgetDataDto> Widgets);

public sealed record DrillDownTargetDto(string TargetType, Guid? TargetId);
