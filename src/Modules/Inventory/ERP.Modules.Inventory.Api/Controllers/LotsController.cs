using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Lots.Commands.CloseLot;
using ERP.Modules.Inventory.Application.Lots.Commands.CreateLot;
using ERP.Modules.Inventory.Application.Lots.Commands.ExpireLot;
using ERP.Modules.Inventory.Application.Lots.Commands.QuarantineLot;
using ERP.Modules.Inventory.Application.Lots.Commands.RecallLot;
using ERP.Modules.Inventory.Application.Lots.Commands.ReleaseLot;
using ERP.Modules.Inventory.Application.Lots.Commands.UpdateLotDetails;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotAvailability;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotById;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotHistory;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotReservations;
using ERP.Modules.Inventory.Application.Lots.Queries.SearchLots;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// Lot Management's own public surface - a master-data/traceability layer over the existing Stock Ledger.
/// No approve/reject/submit/complete pattern here (unlike Cycle Count/Stock Adjustment/Stock Transfer) -
/// this feature has no Workflow integration and no posting responsibility of its own; every status
/// transition is a direct action, and Availability/History/Reservations are pure reads over StockItem/
/// InventoryTransaction/InventoryReservation.
/// </summary>
[Route("api/v1/inventory/lots")]
public sealed class LotsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryLotRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LotDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? productId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchLotsQuery(currentUser.RequireCompanyId(), parameters, productId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryLotRead)]
    [ProducesResponseType(typeof(ApiResponse<LotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLotByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/availability")]
    [Authorize(Policy = InventoryPermissions.InventoryLotRead)]
    [ProducesResponseType(typeof(ApiResponse<LotAvailabilityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailability(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLotAvailabilityQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = InventoryPermissions.InventoryLotRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<InventoryTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLotHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/reservations")]
    [Authorize(Policy = InventoryPermissions.InventoryLotRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<LotReservationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservations(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLotReservationsQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventoryLotCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateLotRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateLotCommand(request.ProductId, request.LotNumber, request.ManufacturingDate, request.ExpirationDate, request.SupplierLotNumber, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryLotUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateDetails(Guid id, UpdateLotDetailsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateLotDetailsCommand(id, request.ManufacturingDate, request.ExpirationDate, request.SupplierLotNumber, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/quarantine")]
    [Authorize(Policy = InventoryPermissions.InventoryLotManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Quarantine(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new QuarantineLotCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/release")]
    [Authorize(Policy = InventoryPermissions.InventoryLotManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ReleaseLotCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/recall")]
    [Authorize(Policy = InventoryPermissions.InventoryLotManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Recall(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RecallLotCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/expire")]
    [Authorize(Policy = InventoryPermissions.InventoryLotManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ExpireLotCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = InventoryPermissions.InventoryLotManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseLotCommand(id), cancellationToken);
        return NoContent();
    }
}
