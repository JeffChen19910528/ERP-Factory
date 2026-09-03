using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CancelPickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CompletePickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ConfirmPickListLine;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ReportPickException;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ResolvePickListLineException;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ShortPickPickListLine;
using ERP.Modules.WarehouseManagement.Application.Picking.Dtos;
using ERP.Modules.WarehouseManagement.Application.Picking.Queries.GetPickListById;
using ERP.Modules.WarehouseManagement.Application.Picking.Queries.SearchPickLists;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PickListStatus = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListStatus;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Confirm/ShortPick/ReportException here is the manual path an operator's UI calls directly; the exact same
/// command handlers are also invoked automatically by PickRfScanConfirmationHandler when RF Device
/// Foundation dispatches a parsed scan (Business Rule 9, docs/specifications/usecases/warehouse/Picking.md).
/// No Workflow approval - direct, permission-gated actions (Business Rule 10).
/// </summary>
[Route("api/v1/warehouse-management/pick-lists")]
public sealed class PickListsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PickListDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] PickListStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPickListsQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingRead)]
    [ProducesResponseType(typeof(ApiResponse<PickListDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPickListByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePickListRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePickListCommand(request.ShipmentId, request.Strategy, request.ZoneCode, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/lines/{lineId:guid}/confirm")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingConfirm)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmLine(Guid id, Guid lineId, ConfirmPickListLineRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new ConfirmPickListLineCommand(
                id, lineId, request.ScannedBinCode, request.ScannedProductId, request.Quantity, request.LotNumber, request.BatchNumber,
                request.SerialNumbers),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/lines/{lineId:guid}/short-pick")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingShortPick)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ShortPickLine(Guid id, Guid lineId, ShortPickPickListLineRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ShortPickPickListLineCommand(id, lineId, request.ShortPickReason), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/lines/{lineId:guid}/report-exception")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingReportException)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReportException(Guid id, Guid lineId, ReportPickExceptionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReportPickExceptionCommand(id, lineId, request.ExceptionReason), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/lines/{lineId:guid}/resolve-exception")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingResolveException)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResolveException(Guid id, Guid lineId, CancellationToken cancellationToken)
    {
        await sender.Send(new ResolvePickListLineExceptionCommand(id, lineId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompletePickListCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPickingCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelPickListCommand(id), cancellationToken);
        return NoContent();
    }
}
