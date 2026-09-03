using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CancelCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CompleteCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockDestinationBin;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockItem;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockSourceBin;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CreateCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ResolveCrossDockException;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskById;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.SearchCrossDockTasks;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CrossDockTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTaskStatus;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Confirm Source Bin/Item/Destination Bin here is the manual path an operator's UI calls directly; the
/// exact same command handlers are also invoked automatically by CrossDockRfScanConfirmationHandler when RF
/// Device Foundation dispatches a parsed scan (Business Rule 11, docs/specifications/usecases/warehouse/
/// CrossDock.md). No Workflow approval - direct, permission-gated actions (Business Rule 12).
/// </summary>
[Route("api/v1/warehouse-management/cross-dock-tasks")]
public sealed class CrossDockTasksController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CrossDockTaskDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] CrossDockTaskStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCrossDockTasksQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockRead)]
    [ProducesResponseType(typeof(ApiResponse<CrossDockTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCrossDockTaskByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<CrossDockHistoryEntryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCrossDockTaskHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCrossDockTaskRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCrossDockTaskCommand(
                request.WarehouseId, request.ProductId, request.Quantity, request.SourceBinId, request.DestinationBinId,
                request.LotNumber, request.BatchNumber, request.SerialNumbers, request.SourceReferenceType, request.SourceReferenceId,
                request.DemandReferenceType, request.DemandReferenceId, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/confirm-source-bin")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockConfirmSourceBin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmSourceBin(Guid id, ConfirmCrossDockSourceBinRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmCrossDockSourceBinCommand(id, request.ScannedBinCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/confirm-item")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockConfirmItem)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmItem(Guid id, ConfirmCrossDockItemRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmCrossDockItemCommand(id, request.ProductId, request.LotNumber, request.BatchNumber, request.SerialNumbers), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/confirm-destination-bin")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockConfirmDestinationBin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmDestinationBin(Guid id, ConfirmCrossDockDestinationBinRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmCrossDockDestinationBinCommand(id, request.ScannedBinCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/resolve-exception")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockResolveException)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResolveException(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ResolveCrossDockExceptionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteCrossDockTaskCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementCrossDockCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelCrossDockTaskCommand(id), cancellationToken);
        return NoContent();
    }
}
