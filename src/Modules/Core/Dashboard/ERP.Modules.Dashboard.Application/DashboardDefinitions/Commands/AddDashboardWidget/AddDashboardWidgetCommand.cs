using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Reporting.Application.Providers;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.AddDashboardWidget;

public sealed record WidgetParameterValueInput(string Name, string Value);

public sealed record WidgetSeriesColumnInput(string ColumnName, string SeriesLabel, int Order);

public sealed record AddDashboardWidgetCommand(
    Guid DashboardDefinitionId,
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
    IReadOnlyCollection<WidgetSeriesColumnInput> SeriesColumns) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardWidget";
    public string Action => "Add";
    public string? EntityId => DashboardDefinitionId.ToString();
}

public sealed class AddDashboardWidgetCommandValidator : AbstractValidator<AddDashboardWidgetCommand>
{
    public AddDashboardWidgetCommandValidator()
    {
        RuleFor(x => x.DashboardDefinitionId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProviderKey).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Width).GreaterThan(0);
        RuleFor(x => x.Height).GreaterThan(0);
        RuleFor(x => x.Row).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Column).GreaterThanOrEqualTo(0);
    }
}

/// <summary>
/// Validates the widget's ProviderKey resolves to a registered IReportDataProvider and that its
/// ParameterValues are acceptable per that provider's own published schema, reusing Reporting Engine's
/// ReportParameterSchemaValidator.ValidateRuntimeValues rather than a second, duplicate validator.
/// </summary>
public sealed class AddDashboardWidgetCommandHandler(
    IDashboardDefinitionRepository repository,
    IReportDataProviderRegistry providerRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddDashboardWidgetCommand, Guid>
{
    public async Task<Guid> Handle(AddDashboardWidgetCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        var provider = providerRegistry.Find(request.ProviderKey)
            ?? throw new BusinessRuleViolationException("DASHBOARD_WIDGET_PROVIDER_UNKNOWN", $"No report data provider is registered for key '{request.ProviderKey}'.");

        var schema = await provider.GetSchemaAsync(cancellationToken);
        var parameterValues = request.ParameterValues.ToDictionary(p => p.Name, p => p.Value);
        ReportParameterSchemaValidator.ValidateRuntimeValues(schema, parameterValues);

        var widgetId = definition.AddWidget(
            request.WidgetType, request.Title, request.ProviderKey, request.ValueColumn, request.Aggregation,
            request.ComparePriorPeriod, request.ChartType, request.LabelColumn, request.Row, request.Column,
            request.Width, request.Height, request.RefreshIntervalSeconds, request.DrillDownTargetType, request.DrillDownTargetId,
            request.ParameterValues.Select(p => (p.Name, p.Value)),
            request.SeriesColumns.Select(s => (s.ColumnName, s.SeriesLabel, s.Order)),
            currentUser.UserId);

        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return widgetId;
    }
}
