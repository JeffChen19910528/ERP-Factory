using ERP.Modules.Dashboard.Domain.DashboardDefinitions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>
/// Aggregate Root - one administratively-configured, reusable dashboard. Tenant-owned, mirroring
/// Reporting's ReportDefinition scope: a dashboard is a platform/tenant-level configuration, not
/// duplicated per Company.
///
/// A DashboardDefinition never queries any module's data directly. Each owned <see cref="DashboardWidget"/>
/// only references a registered IReportDataProvider's ProviderKey (reused verbatim from Reporting Engine's
/// plugin registry) - resolving/running providers and shaping their tabular result into a KPI/Chart/Table
/// payload is entirely the Application layer's GetDashboardDataQuery/DashboardEvaluationService job, never
/// this aggregate's.
///
/// Standard Draft -> Active &lt;-&gt; Inactive -> Archived lifecycle, one domain event per transition.
/// RequiredPermission is an additional, optional visibility gate checked by the Application layer at
/// render time (GetDashboardDataQueryHandler) - beyond the base Dashboard.Definition.Read CRUD policy every
/// other module's aggregate is already gated by, because a Dashboard's contents can expose data from a
/// provider the CRUD-permitted caller may not otherwise be allowed to see (e.g. a Finance-sourced widget on
/// a dashboard an ordinary Sales user can still "read" as a definition, but must not be able to render).
/// </summary>
public sealed class DashboardDefinition : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<DashboardWidget> _widgets = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string Category { get; private set; } = null!;

    public string? Description { get; private set; }

    public DashboardLayout Layout { get; private set; } = null!;

    public string? RequiredPermission { get; private set; }

    public DashboardDefinitionStatus Status { get; private set; }

    public IReadOnlyCollection<DashboardWidget> Widgets => _widgets.AsReadOnly();

    private DashboardDefinition()
    {
    }

    private DashboardDefinition(
        Guid id, Guid tenantId, string code, string name, string category, string? description,
        DashboardLayout layout, string? requiredPermission, Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Category = category;
        Description = description;
        Layout = layout;
        RequiredPermission = requiredPermission;
        Status = DashboardDefinitionStatus.Draft;
        MarkCreated(createdBy);
    }

    public static DashboardDefinition Create(
        Guid tenantId, string code, string name, string category, string? description,
        DashboardLayout? layout, string? requiredPermission, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("DASHBOARD_DEFINITION_CODE_REQUIRED", "Dashboard definition code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DASHBOARD_DEFINITION_NAME_REQUIRED", "Dashboard definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("DASHBOARD_DEFINITION_CATEGORY_REQUIRED", "Dashboard definition category is required.");
        }

        var definition = new DashboardDefinition(
            Guid.NewGuid(), tenantId, code.Trim().ToUpperInvariant(), name.Trim(), category.Trim(),
            description?.Trim(), layout ?? DashboardLayout.Default(), requiredPermission?.Trim(), createdBy);

        definition.RaiseDomainEvent(new DashboardDefinitionCreated(definition.Id, definition.TenantId, definition.Code));
        return definition;
    }

    public void Update(string name, string category, string? description, DashboardLayout layout, string? requiredPermission, Guid actorId)
    {
        EnsureDraft();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DASHBOARD_DEFINITION_NAME_REQUIRED", "Dashboard definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainException("DASHBOARD_DEFINITION_CATEGORY_REQUIRED", "Dashboard definition category is required.");
        }

        ArgumentNullException.ThrowIfNull(layout);

        Name = name.Trim();
        Category = category.Trim();
        Description = description?.Trim();
        Layout = layout;
        RequiredPermission = requiredPermission?.Trim();

        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardDefinitionUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (DashboardDefinitionStatus.Draft or DashboardDefinitionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_INVALID_TRANSITION", "Only a Draft or Inactive dashboard definition can become Active.");
        }

        if (_widgets.Count == 0)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_NO_WIDGETS", "A dashboard definition requires at least one widget before it can be activated.");
        }

        Status = DashboardDefinitionStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardDefinitionActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != DashboardDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_INVALID_TRANSITION", "Only an Active dashboard definition can become Inactive.");
        }

        Status = DashboardDefinitionStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardDefinitionDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != DashboardDefinitionStatus.Inactive)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_INVALID_TRANSITION", "Only an Inactive dashboard definition can be archived.");
        }

        Status = DashboardDefinitionStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new DashboardDefinitionArchived(Id));
    }

    public Guid AddWidget(
        WidgetType widgetType, string title, string providerKey,
        string? valueColumn, KpiAggregation? aggregation, bool comparePriorPeriod,
        ChartType? chartType, string? labelColumn,
        int row, int column, int width, int height, int? refreshIntervalSeconds,
        DrillDownTargetType drillDownTargetType, Guid? drillDownTargetId,
        IEnumerable<(string Name, string Value)> parameterValues,
        IEnumerable<(string ColumnName, string SeriesLabel, int Order)> seriesColumns,
        Guid actorId)
    {
        EnsureNotArchived();

        var widget = new DashboardWidget(
            Id, widgetType, title, providerKey, valueColumn, aggregation, comparePriorPeriod,
            chartType, labelColumn, row, column, width, height, refreshIntervalSeconds,
            drillDownTargetType, drillDownTargetId);

        widget.ReplaceParameterValues(parameterValues);
        widget.ReplaceSeriesColumns(seriesColumns);

        _widgets.Add(widget);
        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardWidgetAdded(Id, widget.Id));

        return widget.Id;
    }

    public void UpdateWidget(
        Guid widgetId, WidgetType widgetType, string title, string providerKey,
        string? valueColumn, KpiAggregation? aggregation, bool comparePriorPeriod,
        ChartType? chartType, string? labelColumn, int? refreshIntervalSeconds,
        DrillDownTargetType drillDownTargetType, Guid? drillDownTargetId,
        IEnumerable<(string Name, string Value)> parameterValues,
        IEnumerable<(string ColumnName, string SeriesLabel, int Order)> seriesColumns,
        Guid actorId)
    {
        EnsureNotArchived();
        var widget = FindWidget(widgetId);

        widget.Update(
            widgetType, title, providerKey, valueColumn, aggregation, comparePriorPeriod,
            chartType, labelColumn, refreshIntervalSeconds, drillDownTargetType, drillDownTargetId);
        widget.ReplaceParameterValues(parameterValues);
        widget.ReplaceSeriesColumns(seriesColumns);

        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardWidgetUpdated(Id, widgetId));
    }

    public void RemoveWidget(Guid widgetId, Guid actorId)
    {
        EnsureNotArchived();
        var widget = FindWidget(widgetId);

        _widgets.Remove(widget);
        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardWidgetRemoved(Id, widgetId));
    }

    public void RepositionWidget(Guid widgetId, int row, int column, int width, int height, Guid actorId)
    {
        EnsureNotArchived();
        var widget = FindWidget(widgetId);

        widget.Reposition(row, column, width, height);
        MarkUpdated(actorId);
        RaiseDomainEvent(new DashboardWidgetRepositioned(Id, widgetId));
    }

    private DashboardWidget FindWidget(Guid widgetId) =>
        _widgets.FirstOrDefault(w => w.Id == widgetId)
        ?? throw new EntityNotFoundException(nameof(DashboardWidget), widgetId);

    private void EnsureDraft()
    {
        if (Status != DashboardDefinitionStatus.Draft)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_NOT_DRAFT", "Only a Draft dashboard definition can be modified.");
        }
    }

    private void EnsureNotArchived()
    {
        if (Status == DashboardDefinitionStatus.Archived)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_ARCHIVED", "An archived dashboard definition cannot be modified.");
        }
    }
}
