namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Dtos;

public sealed record WidgetParameterValueDto(string Name, string Value);

public sealed record WidgetSeriesColumnDto(string ColumnName, string SeriesLabel, int Order);

public sealed record DashboardWidgetDto(
    Guid Id,
    string WidgetType,
    string Title,
    string ProviderKey,
    string? ValueColumn,
    string? Aggregation,
    bool ComparePriorPeriod,
    string? ChartType,
    string? LabelColumn,
    int Row,
    int Column,
    int Width,
    int Height,
    int? RefreshIntervalSeconds,
    string DrillDownTargetType,
    Guid? DrillDownTargetId,
    IReadOnlyCollection<WidgetParameterValueDto> ParameterValues,
    IReadOnlyCollection<WidgetSeriesColumnDto> SeriesColumns);

public sealed record DashboardLayoutDto(int ColumnCount, int RowHeightPx, int GapPx);

public sealed record DashboardDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    string? Description,
    DashboardLayoutDto Layout,
    string? RequiredPermission,
    string Status,
    IReadOnlyCollection<DashboardWidgetDto> Widgets);
