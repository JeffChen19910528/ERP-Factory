using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Reservations.Commands.CancelReservation;
using ERP.Modules.Inventory.Application.Reservations.Commands.ReleaseReservation;
using ERP.Modules.Inventory.Application.Reservations.Commands.ReserveInventory;
using ERP.Modules.Inventory.Application.Reservations.Commands.RollbackAllocation;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationDetail;
using ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationHistory;
using ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationStatus;
using ERP.Modules.Inventory.Application.Reservations.Queries.SearchReservations;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// Full REST surface for Inventory Reservation. Permission policies use the `Sales.Inventory.*`
/// prefix exactly as this feature specifies (Reserve/Release/Override) - Sales is currently the only
/// consumer, so the codes name the consuming context rather than this module's own name; a future
/// consumer (e.g. Purchase) would get its own prefix, not reuse Sales'.
/// </summary>
[Route("api/v1/inventory/reservations")]
public sealed class ReservationsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<InventoryReservationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchReservationsQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<InventoryReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReservationDetailQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/status")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<ReservationStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReservationStatusQuery(id, null, null), cancellationToken);
        return Success(result);
    }

    /// <summary>Lets a requesting document (e.g. Sales, by SalesOrderId) look up its own reservation's
    /// status without needing to know the InventoryReservation's own id.</summary>
    [HttpGet("by-source")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<ReservationStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatusBySource([FromQuery] string sourceModule, [FromQuery] string sourceEntityId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReservationStatusQuery(null, sourceModule, sourceEntityId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<ReservationHistoryEntryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetReservationHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.SalesInventoryReserve)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Reserve(ReserveInventoryRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new ReserveInventoryCommand(
            request.SourceModule, request.SourceEntityId, request.WarehouseId, request.Priority, request.ExpiresAt, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/release")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRelease)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Release(Guid id, ReleaseReservationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReleaseReservationCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRelease)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancelReservationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelReservationCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }

    /// <summary>Administrative, allocation-level rollback - see RollbackAllocationCommand's doc comment.</summary>
    [HttpPost("{id:guid}/rollback")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryOverride)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Rollback(Guid id, RollbackAllocationRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RollbackAllocationCommand(id, request.AllocationId, request.Reason), cancellationToken);
        return NoContent();
    }
}
