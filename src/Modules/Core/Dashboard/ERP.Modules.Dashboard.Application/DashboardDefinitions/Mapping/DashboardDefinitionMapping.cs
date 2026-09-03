using ERP.Modules.Dashboard.Application.DashboardDefinitions.Dtos;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Mapping;

public static class DashboardDefinitionMapping
{
    public static DashboardDefinitionDto ToDto(this DashboardDefinition definition) => new(
        definition.Id,
        definition.Code,
        definition.Name,
        definition.Category,
        definition.Description,
        new DashboardLayoutDto(definition.Layout.ColumnCount, definition.Layout.RowHeightPx, definition.Layout.GapPx),
        definition.RequiredPermission,
        definition.Status.ToString(),
        definition.Widgets.OrderBy(w => w.Row).ThenBy(w => w.Column).Select(w => w.ToDto()).ToList());

    public static DashboardWidgetDto ToDto(this DashboardWidget widget) => new(
        widget.Id,
        widget.WidgetType.ToString(),
        widget.Title,
        widget.ProviderKey,
        widget.ValueColumn,
        widget.Aggregation?.ToString(),
        widget.ComparePriorPeriod,
        widget.ChartType?.ToString(),
        widget.LabelColumn,
        widget.Row,
        widget.Column,
        widget.Width,
        widget.Height,
        widget.RefreshIntervalSeconds,
        widget.DrillDownTargetType.ToString(),
        widget.DrillDownTargetId,
        widget.ParameterValues.Select(p => new WidgetParameterValueDto(p.Name, p.Value)).ToList(),
        widget.SeriesColumns.OrderBy(s => s.Order).Select(s => new WidgetSeriesColumnDto(s.ColumnName, s.SeriesLabel, s.Order)).ToList());
}
