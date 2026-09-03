using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Dashboard.UnitTests.DashboardDefinitions;

public class DashboardDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static DashboardDefinition CreateDefinition() =>
        DashboardDefinition.Create(TenantId, "audit-overview", "Audit Overview", "Platform", "Demonstration dashboard", null, null, ActorId);

    private static Guid AddKpiWidget(DashboardDefinition definition) =>
        definition.AddWidget(
            WidgetType.KpiCard, "Audit Entries (30d)", "Core.AuditLog",
            valueColumn: "EntityId", aggregation: KpiAggregation.Count, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 4, height: 2, refreshIntervalSeconds: 60,
            drillDownTargetType: DrillDownTargetType.None, drillDownTargetId: null,
            parameterValues: [], seriesColumns: [], actorId: ActorId);

    [Fact]
    public void Create_Should_CreateDraftDefinition()
    {
        var definition = CreateDefinition();

        definition.Code.Should().Be("AUDIT-OVERVIEW");
        definition.Status.Should().Be(DashboardDefinitionStatus.Draft);
        definition.Layout.ColumnCount.Should().Be(12);
        definition.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "DashboardDefinitionCreated");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Throw_When_CodeMissing(string code)
    {
        var act = () => DashboardDefinition.Create(TenantId, code, "Name", "Category", null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_CODE_REQUIRED");
    }

    [Fact]
    public void Activate_Should_Throw_When_NoWidgets()
    {
        var definition = CreateDefinition();

        var act = () => definition.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_NO_WIDGETS");
    }

    [Fact]
    public void Activate_Should_Succeed_When_AtLeastOneWidget()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);

        definition.Activate(ActorId);

        definition.Status.Should().Be(DashboardDefinitionStatus.Active);
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "DashboardDefinitionActivated");
    }

    [Fact]
    public void Activate_Should_Throw_When_AlreadyActive()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);
        definition.Activate(ActorId);

        var act = () => definition.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Deactivate_Should_Throw_When_NotActive()
    {
        var definition = CreateDefinition();

        var act = () => definition.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void FullLifecycle_DraftActiveInactiveArchived_Should_Succeed()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);

        definition.Activate(ActorId);
        definition.Deactivate(ActorId);
        definition.Activate(ActorId);
        definition.Deactivate(ActorId);
        definition.Archive(ActorId);

        definition.Status.Should().Be(DashboardDefinitionStatus.Archived);
        definition.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);
        definition.Activate(ActorId);

        var act = () => definition.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);
        definition.Activate(ActorId);

        var act = () => definition.Update("New Name", "New Category", null, DashboardLayout.Default(), null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void AddWidget_Should_AddWidget_And_RaiseEvent()
    {
        var definition = CreateDefinition();

        var widgetId = AddKpiWidget(definition);

        definition.Widgets.Should().ContainSingle(w => w.Id == widgetId);
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "DashboardWidgetAdded");
    }

    [Fact]
    public void AddWidget_KpiCard_Should_Throw_When_ValueColumnOrAggregationMissing()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddWidget(
            WidgetType.KpiCard, "Title", "Core.AuditLog",
            valueColumn: null, aggregation: null, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 4, height: 2, refreshIntervalSeconds: null,
            drillDownTargetType: DrillDownTargetType.None, drillDownTargetId: null,
            parameterValues: [], seriesColumns: [], actorId: ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DASHBOARD_WIDGET_KPI_CONFIG_REQUIRED");
    }

    [Fact]
    public void AddWidget_Chart_Should_Throw_When_LabelColumnOrChartTypeMissing()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddWidget(
            WidgetType.Chart, "Title", "Core.ReportExecutionHistory",
            valueColumn: null, aggregation: null, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 6, height: 3, refreshIntervalSeconds: null,
            drillDownTargetType: DrillDownTargetType.None, drillDownTargetId: null,
            parameterValues: [], seriesColumns: [], actorId: ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DASHBOARD_WIDGET_CHART_CONFIG_REQUIRED");
    }

    [Fact]
    public void AddWidget_Should_Throw_When_DrillDownTargetIdMissing()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddWidget(
            WidgetType.KpiCard, "Title", "Core.AuditLog",
            valueColumn: "EntityId", aggregation: KpiAggregation.Count, comparePriorPeriod: false,
            chartType: null, labelColumn: null,
            row: 0, column: 0, width: 4, height: 2, refreshIntervalSeconds: null,
            drillDownTargetType: DrillDownTargetType.ReportDefinition, drillDownTargetId: null,
            parameterValues: [], seriesColumns: [], actorId: ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DASHBOARD_WIDGET_DRILLDOWN_TARGET_ID_REQUIRED");
    }

    [Fact]
    public void UpdateWidget_Should_ReplaceConfiguration()
    {
        var definition = CreateDefinition();
        var widgetId = AddKpiWidget(definition);

        definition.UpdateWidget(
            widgetId, WidgetType.KpiCard, "Renamed", "Core.AuditLog",
            valueColumn: "EntityId", aggregation: KpiAggregation.Sum, comparePriorPeriod: true,
            chartType: null, labelColumn: null, refreshIntervalSeconds: 120,
            drillDownTargetType: DrillDownTargetType.None, drillDownTargetId: null,
            parameterValues: [("moduleName", "Sales")], seriesColumns: [], actorId: ActorId);

        var widget = definition.Widgets.Single(w => w.Id == widgetId);
        widget.Title.Should().Be("Renamed");
        widget.Aggregation.Should().Be(KpiAggregation.Sum);
        widget.ComparePriorPeriod.Should().BeTrue();
        widget.ParameterValues.Should().ContainSingle(p => p.Name == "moduleName" && p.Value == "Sales");
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "DashboardWidgetUpdated");
    }

    [Fact]
    public void UpdateWidget_Should_Throw_When_WidgetNotFound()
    {
        var definition = CreateDefinition();

        var act = () => definition.UpdateWidget(
            Guid.NewGuid(), WidgetType.KpiCard, "Title", "Core.AuditLog",
            "EntityId", KpiAggregation.Count, false, null, null, null,
            DrillDownTargetType.None, null, [], [], ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void RemoveWidget_Should_RemoveWidget_And_RaiseEvent()
    {
        var definition = CreateDefinition();
        var widgetId = AddKpiWidget(definition);

        definition.RemoveWidget(widgetId, ActorId);

        definition.Widgets.Should().BeEmpty();
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "DashboardWidgetRemoved");
    }

    [Fact]
    public void RepositionWidget_Should_UpdateGridPosition()
    {
        var definition = CreateDefinition();
        var widgetId = AddKpiWidget(definition);

        definition.RepositionWidget(widgetId, row: 2, column: 4, width: 6, height: 3, actorId: ActorId);

        var widget = definition.Widgets.Single(w => w.Id == widgetId);
        widget.Row.Should().Be(2);
        widget.Column.Should().Be(4);
        widget.Width.Should().Be(6);
        widget.Height.Should().Be(3);
        definition.DomainEvents.Should().Contain(e => e.GetType().Name == "DashboardWidgetRepositioned");
    }

    [Fact]
    public void RepositionWidget_Should_Throw_When_SizeInvalid()
    {
        var definition = CreateDefinition();
        var widgetId = AddKpiWidget(definition);

        var act = () => definition.RepositionWidget(widgetId, row: 0, column: 0, width: 0, height: 2, actorId: ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DASHBOARD_WIDGET_INVALID_SIZE");
    }

    [Fact]
    public void ModifyWidgets_Should_Throw_When_Archived()
    {
        var definition = CreateDefinition();
        AddKpiWidget(definition);
        definition.Activate(ActorId);
        definition.Deactivate(ActorId);
        definition.Archive(ActorId);

        var act = () => AddKpiWidget(definition);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DASHBOARD_DEFINITION_ARCHIVED");
    }
}
