using ERP.SharedKernel.Domain;

namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>Owned child entity - one resolved parameter value a DashboardWidget supplies to its provider's
/// GetDataAsync call. Mirrors Reporting's ReportExecutionParameter shape (name/value pair), but unlike a
/// ReportDefinition's own declared ReportParameter, a widget supplies concrete values directly (a
/// dashboard widget always runs with one fixed parameter set, never prompts the viewer for parameters).</summary>
public sealed class WidgetParameterValue : Entity<Guid>
{
    public Guid DashboardWidgetId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private WidgetParameterValue()
    {
    }

    internal WidgetParameterValue(Guid dashboardWidgetId, string name, string value)
        : base(Guid.NewGuid())
    {
        DashboardWidgetId = dashboardWidgetId;
        Name = name;
        Value = value;
    }
}
