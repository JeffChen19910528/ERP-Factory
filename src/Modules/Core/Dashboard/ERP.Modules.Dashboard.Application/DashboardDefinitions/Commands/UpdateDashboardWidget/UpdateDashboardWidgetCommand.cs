using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.AddDashboardWidget;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Reporting.Application.Providers;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.UpdateDashboardWidget;

public sealed record UpdateDashboardWidgetCommand(
    Guid DashboardDefinitionId,
    Guid WidgetId,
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
    IReadOnlyCollection<WidgetSeriesColumnInput> SeriesColumns) : ICommand, IAuditableCommand
{
    public string ModuleName => "Dashboard";
    public string EntityName => "DashboardWidget";
    public string Action => "Update";
    public string? EntityId => WidgetId.ToString();
}

public sealed class UpdateDashboardWidgetCommandValidator : AbstractValidator<UpdateDashboardWidgetCommand>
{
    public UpdateDashboardWidgetCommandValidator()
    {
        RuleFor(x => x.DashboardDefinitionId).NotEmpty();
        RuleFor(x => x.WidgetId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ProviderKey).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateDashboardWidgetCommandHandler(
    IDashboardDefinitionRepository repository,
    IReportDataProviderRegistry providerRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateDashboardWidgetCommand>
{
    public async Task Handle(UpdateDashboardWidgetCommand request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        var provider = providerRegistry.Find(request.ProviderKey)
            ?? throw new BusinessRuleViolationException("DASHBOARD_WIDGET_PROVIDER_UNKNOWN", $"No report data provider is registered for key '{request.ProviderKey}'.");

        var schema = await provider.GetSchemaAsync(cancellationToken);
        var parameterValues = request.ParameterValues.ToDictionary(p => p.Name, p => p.Value);
        ReportParameterSchemaValidator.ValidateRuntimeValues(schema, parameterValues);

        definition.UpdateWidget(
            request.WidgetId, request.WidgetType, request.Title, request.ProviderKey, request.ValueColumn,
            request.Aggregation, request.ComparePriorPeriod, request.ChartType, request.LabelColumn,
            request.RefreshIntervalSeconds, request.DrillDownTargetType, request.DrillDownTargetId,
            request.ParameterValues.Select(p => (p.Name, p.Value)),
            request.SeriesColumns.Select(s => (s.ColumnName, s.SeriesLabel, s.Order)),
            currentUser.UserId);

        repository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
