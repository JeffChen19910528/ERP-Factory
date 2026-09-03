using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CompletePutAwayTask;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayBin;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayItem;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CreatePutAwayTask;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ResolvePutAwayException;
using ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;
using ERP.Modules.WarehouseManagement.Application.PutAway.Queries.GetPutAwayTaskById;
using ERP.Modules.WarehouseManagement.Application.PutAway.Queries.SearchPutAwayTasks;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PutAwayTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTaskStatus;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Confirm Bin/Item here is the manual path an operator's UI calls directly; the exact same command
/// handlers are also invoked automatically by PutAwayRfScanConfirmationHandler when RF Device Foundation
/// dispatches a parsed scan (Business Rule 11, docs/specifications/usecases/warehouse/PutAway.md). No
/// Workflow approval - direct, permission-gated actions (Business Rule 12).
/// </summary>
[Route("api/v1/warehouse-management/put-away-tasks")]
public sealed class PutAwayTasksController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PutAwayTaskDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] PutAwayTaskStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPutAwayTasksQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayRead)]
    [ProducesResponseType(typeof(ApiResponse<PutAwayTaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPutAwayTaskByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePutAwayTaskRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePutAwayTaskCommand(
                request.WarehouseId, request.ProductId, request.Quantity, request.LotNumber, request.BatchNumber, request.SerialNumbers,
                request.Strategy, request.ExplicitBinId, request.ZoneCode, request.Priority, request.SourceReferenceType,
                request.SourceReferenceId, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/confirm-bin")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayConfirmBin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmBin(Guid id, ConfirmPutAwayBinRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmPutAwayBinCommand(id, request.ScannedBinCode), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/confirm-item")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayConfirmItem)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmItem(Guid id, ConfirmPutAwayItemRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmPutAwayItemCommand(id, request.LotNumber, request.BatchNumber, request.SerialNumbers), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/resolve-exception")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayResolveException)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResolveException(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ResolvePutAwayExceptionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementPutAwayComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompletePutAwayTaskCommand(id), cancellationToken);
        return NoContent();
    }
}
