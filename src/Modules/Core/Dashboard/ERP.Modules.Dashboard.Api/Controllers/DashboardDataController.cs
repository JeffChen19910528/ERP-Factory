using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Dashboard.Application.DashboardData.Dtos;
using ERP.Modules.Dashboard.Application.DashboardData.Queries.GetDashboardData;
using ERP.Modules.Dashboard.Application.DashboardData.Queries.GetWidgetDrillDownTarget;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Dashboard.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Dashboard.Api.Controllers;

/// <summary>
/// The Dashboard Framework's runtime rendering surface, distinct from DashboardDefinitionsController's
/// CRUD/admin surface. GetData is additionally gated at the Application layer against the requested
/// dashboard's own RequiredPermission (see GetDashboardDataQueryHandler) beyond this controller's base
/// Dashboard.Definition.Read policy - a caller may be allowed to see a dashboard's configuration but still
/// be denied its rendered data if the dashboard declares a stricter RequiredPermission.
/// </summary>
[Route("api/v1/core/dashboards")]
public sealed class DashboardDataController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}/data")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<DashboardDataDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetData(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDashboardDataQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/widgets/{widgetId:guid}/drilldown")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<DrillDownTargetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWidgetDrillDownTarget(Guid id, Guid widgetId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWidgetDrillDownTargetQuery(id, widgetId), cancellationToken);
        return Success(result);
    }
}
