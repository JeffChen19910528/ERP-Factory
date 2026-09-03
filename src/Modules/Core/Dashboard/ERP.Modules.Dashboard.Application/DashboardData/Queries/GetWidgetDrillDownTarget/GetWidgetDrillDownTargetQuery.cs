using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Application.DashboardData.Dtos;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardData.Queries.GetWidgetDrillDownTarget;

/// <summary>
/// Given a widget's DrillDownTarget (data on the widget, never per-widget navigation code), returns what
/// the frontend should navigate to when the widget is clicked - either another DashboardDefinition or a
/// Reporting Engine ReportDefinition. Resolving the target's own current existence/permission is the
/// caller's (frontend's) responsibility when it fetches that target itself; this query only echoes back
/// the widget's declared target.
/// </summary>
public sealed record GetWidgetDrillDownTargetQuery(Guid DashboardDefinitionId, Guid WidgetId) : IQuery<DrillDownTargetDto>;

public sealed class GetWidgetDrillDownTargetQueryHandler(IDashboardDefinitionRepository repository)
    : IRequestHandler<GetWidgetDrillDownTargetQuery, DrillDownTargetDto>
{
    public async Task<DrillDownTargetDto> Handle(GetWidgetDrillDownTargetQuery request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        var widget = definition.Widgets.FirstOrDefault(w => w.Id == request.WidgetId)
            ?? throw new EntityNotFoundException(nameof(DashboardWidget), request.WidgetId);

        return new DrillDownTargetDto(widget.DrillDownTargetType.ToString(), widget.DrillDownTargetId);
    }
}
