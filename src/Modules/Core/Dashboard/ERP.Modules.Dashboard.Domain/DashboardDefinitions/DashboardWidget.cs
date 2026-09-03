using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>
/// Owned child entity of DashboardDefinition - one tile on the dashboard grid. References a registered
/// IReportDataProvider (reused verbatim from Reporting Engine) by its ProviderKey plus this widget's own
/// resolved ParameterValues (validated against the same provider's schema by the Application layer's
/// ReportParameterSchemaValidator, never a second, duplicate validator).
///
/// KpiCard widgets declare ValueColumn/Aggregation/PriorPeriod fields; Chart widgets declare
/// LabelColumn/ChartType/SeriesColumns; Table widgets use neither (the provider's raw columns are shown
/// as-is). Position/Size are this widget's own normalized grid coordinates - see DashboardLayout's XML
/// doc for why they live here rather than duplicated in the dashboard-wide layout JSON.
/// </summary>
public sealed class DashboardWidget : Entity<Guid>
{
    private readonly List<WidgetParameterValue> _parameterValues = [];
    private readonly List<WidgetSeriesColumn> _seriesColumns = [];

    public Guid DashboardDefinitionId { get; private set; }

    public WidgetType WidgetType { get; private set; }

    public string Title { get; private set; } = null!;

    public string ProviderKey { get; private set; } = null!;

    // KpiCard-specific
    public string? ValueColumn { get; private set; }

    public KpiAggregation? Aggregation { get; private set; }

    public bool ComparePriorPeriod { get; private set; }

    // Chart-specific
    public ChartType? ChartType { get; private set; }

    public string? LabelColumn { get; private set; }

    // Grid position
    public int Row { get; private set; }

    public int Column { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int? RefreshIntervalSeconds { get; private set; }

    // Drill-down navigation (data, not per-widget logic)
    public DrillDownTargetType DrillDownTargetType { get; private set; } = DrillDownTargetType.None;

    public Guid? DrillDownTargetId { get; private set; }

    public IReadOnlyCollection<WidgetParameterValue> ParameterValues => _parameterValues.AsReadOnly();

    public IReadOnlyCollection<WidgetSeriesColumn> SeriesColumns => _seriesColumns.AsReadOnly();

    private DashboardWidget()
    {
    }

    internal DashboardWidget(
        Guid dashboardDefinitionId,
        WidgetType widgetType,
        string title,
        string providerKey,
        string? valueColumn,
        KpiAggregation? aggregation,
        bool comparePriorPeriod,
        ChartType? chartType,
        string? labelColumn,
        int row,
        int column,
        int width,
        int height,
        int? refreshIntervalSeconds,
        DrillDownTargetType drillDownTargetType,
        Guid? drillDownTargetId)
        : base(Guid.NewGuid())
    {
        DashboardDefinitionId = dashboardDefinitionId;
        ApplyCore(widgetType, title, providerKey, valueColumn, aggregation, comparePriorPeriod, chartType, labelColumn, refreshIntervalSeconds, drillDownTargetType, drillDownTargetId);
        Reposition(row, column, width, height);
    }

    internal void Update(
        WidgetType widgetType,
        string title,
        string providerKey,
        string? valueColumn,
        KpiAggregation? aggregation,
        bool comparePriorPeriod,
        ChartType? chartType,
        string? labelColumn,
        int? refreshIntervalSeconds,
        DrillDownTargetType drillDownTargetType,
        Guid? drillDownTargetId) =>
        ApplyCore(widgetType, title, providerKey, valueColumn, aggregation, comparePriorPeriod, chartType, labelColumn, refreshIntervalSeconds, drillDownTargetType, drillDownTargetId);

    internal void Reposition(int row, int column, int width, int height)
    {
        if (row < 0 || column < 0)
        {
            throw new DomainException("DASHBOARD_WIDGET_INVALID_POSITION", "Widget row/column must be zero or greater.");
        }

        if (width <= 0 || height <= 0)
        {
            throw new DomainException("DASHBOARD_WIDGET_INVALID_SIZE", "Widget width/height must be greater than zero.");
        }

        Row = row;
        Column = column;
        Width = width;
        Height = height;
    }

    internal void ReplaceParameterValues(IEnumerable<(string Name, string Value)> values)
    {
        _parameterValues.Clear();
        foreach (var (name, value) in values)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new DomainException("DASHBOARD_WIDGET_PARAMETER_NAME_REQUIRED", "Widget parameter name is required.");
            }

            _parameterValues.Add(new WidgetParameterValue(Id, name.Trim(), value));
        }
    }

    internal void ReplaceSeriesColumns(IEnumerable<(string ColumnName, string SeriesLabel, int Order)> columns)
    {
        _seriesColumns.Clear();
        foreach (var (columnName, seriesLabel, order) in columns)
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                throw new DomainException("DASHBOARD_WIDGET_SERIES_COLUMN_REQUIRED", "Chart widget series column name is required.");
            }

            _seriesColumns.Add(new WidgetSeriesColumn(Id, columnName.Trim(), seriesLabel, order));
        }
    }

    private void ApplyCore(
        WidgetType widgetType,
        string title,
        string providerKey,
        string? valueColumn,
        KpiAggregation? aggregation,
        bool comparePriorPeriod,
        ChartType? chartType,
        string? labelColumn,
        int? refreshIntervalSeconds,
        DrillDownTargetType drillDownTargetType,
        Guid? drillDownTargetId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("DASHBOARD_WIDGET_TITLE_REQUIRED", "Widget title is required.");
        }

        if (string.IsNullOrWhiteSpace(providerKey))
        {
            throw new DomainException("DASHBOARD_WIDGET_PROVIDER_KEY_REQUIRED", "Widget provider key is required.");
        }

        if (widgetType == WidgetType.KpiCard && (string.IsNullOrWhiteSpace(valueColumn) || aggregation is null))
        {
            throw new DomainException("DASHBOARD_WIDGET_KPI_CONFIG_REQUIRED", "A KpiCard widget requires a ValueColumn and an Aggregation.");
        }

        if (widgetType == WidgetType.Chart && (string.IsNullOrWhiteSpace(labelColumn) || chartType is null))
        {
            throw new DomainException("DASHBOARD_WIDGET_CHART_CONFIG_REQUIRED", "A Chart widget requires a LabelColumn and a ChartType.");
        }

        if (refreshIntervalSeconds is <= 0)
        {
            throw new DomainException("DASHBOARD_WIDGET_INVALID_REFRESH_INTERVAL", "RefreshIntervalSeconds must be greater than zero when set.");
        }

        if (drillDownTargetType != DrillDownTargetType.None && drillDownTargetId is null)
        {
            throw new DomainException("DASHBOARD_WIDGET_DRILLDOWN_TARGET_ID_REQUIRED", "A DrillDownTargetId is required when a DrillDownTargetType is set.");
        }

        WidgetType = widgetType;
        Title = title.Trim();
        ProviderKey = providerKey.Trim();
        ValueColumn = widgetType == WidgetType.KpiCard ? valueColumn!.Trim() : null;
        Aggregation = widgetType == WidgetType.KpiCard ? aggregation : null;
        ComparePriorPeriod = widgetType == WidgetType.KpiCard && comparePriorPeriod;
        ChartType = widgetType == WidgetType.Chart ? chartType : null;
        LabelColumn = widgetType == WidgetType.Chart ? labelColumn!.Trim() : null;
        RefreshIntervalSeconds = refreshIntervalSeconds;
        DrillDownTargetType = drillDownTargetType;
        DrillDownTargetId = drillDownTargetType == DrillDownTargetType.None ? null : drillDownTargetId;
    }
}
