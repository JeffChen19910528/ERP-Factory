using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Api.Contracts;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.ActivateDashboardDefinition;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.AddDashboardWidget;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.ArchiveDashboardDefinition;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.CreateDashboardDefinition;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.DeactivateDashboardDefinition;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.RemoveDashboardWidget;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.RepositionDashboardWidget;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.UpdateDashboardDefinition;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Commands.UpdateDashboardWidget;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Dtos;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.GetDashboardDefinitionById;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.SearchDashboardDefinitions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Dashboard.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Dashboard.Api.Controllers;

[Route("api/v1/core/dashboards")]
public sealed class DashboardDefinitionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DashboardDefinitionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string? category,
        [FromQuery] string? status,
        [FromQuery] PagedQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchDashboardDefinitionsQuery(currentUser.TenantId, category, status, parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionRead)]
    [ProducesResponseType(typeof(ApiResponse<DashboardDefinitionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDashboardDefinitionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateDashboardDefinitionRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateDashboardDefinitionCommand(
                request.Code, request.Name, request.Category, request.Description,
                request.ColumnCount, request.RowHeightPx, request.GapPx, request.RequiredPermission),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateDashboardDefinitionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateDashboardDefinitionCommand(
                id, request.Name, request.Category, request.Description,
                request.ColumnCount, request.RowHeightPx, request.GapPx, request.RequiredPermission),
            cancellationToken);

        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionActivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateDashboardDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionDeactivate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateDashboardDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = DashboardPermissions.DashboardDefinitionArchive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveDashboardDefinitionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/widgets")]
    [Authorize(Policy = DashboardPermissions.DashboardWidgetManage)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddWidget(Guid id, AddDashboardWidgetRequest request, CancellationToken cancellationToken)
    {
        var widgetId = await sender.Send(
            new AddDashboardWidgetCommand(
                id, request.WidgetType, request.Title, request.ProviderKey, request.ValueColumn, request.Aggregation,
                request.ComparePriorPeriod, request.ChartType, request.LabelColumn, request.Row, request.Column,
                request.Width, request.Height, request.RefreshIntervalSeconds, request.DrillDownTargetType,
                request.DrillDownTargetId, request.ParameterValues, request.SeriesColumns),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(widgetId));
    }

    [HttpPut("{id:guid}/widgets/{widgetId:guid}")]
    [Authorize(Policy = DashboardPermissions.DashboardWidgetManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateWidget(Guid id, Guid widgetId, UpdateDashboardWidgetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateDashboardWidgetCommand(
                id, widgetId, request.WidgetType, request.Title, request.ProviderKey, request.ValueColumn,
                request.Aggregation, request.ComparePriorPeriod, request.ChartType, request.LabelColumn,
                request.RefreshIntervalSeconds, request.DrillDownTargetType, request.DrillDownTargetId,
                request.ParameterValues, request.SeriesColumns),
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}/widgets/{widgetId:guid}")]
    [Authorize(Policy = DashboardPermissions.DashboardWidgetManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveWidget(Guid id, Guid widgetId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveDashboardWidgetCommand(id, widgetId), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/widgets/{widgetId:guid}/reposition")]
    [Authorize(Policy = DashboardPermissions.DashboardWidgetManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RepositionWidget(Guid id, Guid widgetId, RepositionDashboardWidgetRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RepositionDashboardWidgetCommand(id, widgetId, request.Row, request.Column, request.Width, request.Height), cancellationToken);
        return NoContent();
    }
}
