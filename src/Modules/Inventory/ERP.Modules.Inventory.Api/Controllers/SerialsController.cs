using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Serials.Commands.CloseSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.CreateSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.ExpireSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.QuarantineSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.RecallSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.ReleaseSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.UpdateSerialDetails;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialAvailability;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialById;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialHistory;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialReservations;
using ERP.Modules.Inventory.Application.Serials.Queries.SearchSerials;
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
/// Serial Number Management's own public surface - mirrors BatchesController/LotsController exactly (no
/// Workflow/Attachment integration, no posting responsibility of its own).
/// </summary>
[Route("api/v1/inventory/serials")]
public sealed class SerialsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventorySerialRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SerialDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? productId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchSerialsQuery(currentUser.RequireCompanyId(), parameters, productId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventorySerialRead)]
    [ProducesResponseType(typeof(ApiResponse<SerialDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSerialByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/availability")]
    [Authorize(Policy = InventoryPermissions.InventorySerialRead)]
    [ProducesResponseType(typeof(ApiResponse<SerialAvailabilityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailability(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSerialAvailabilityQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = InventoryPermissions.InventorySerialRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<InventoryTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSerialHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/reservations")]
    [Authorize(Policy = InventoryPermissions.InventorySerialRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<SerialReservationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservations(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSerialReservationsQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventorySerialCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSerialRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSerialCommand(request.ProductId, request.SerialNumber, request.LotId, request.BatchId, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventorySerialUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateDetails(Guid id, UpdateSerialDetailsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateSerialDetailsCommand(id, request.LotId, request.BatchId, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/quarantine")]
    [Authorize(Policy = InventoryPermissions.InventorySerialManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Quarantine(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new QuarantineSerialCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/release")]
    [Authorize(Policy = InventoryPermissions.InventorySerialManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ReleaseSerialCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/recall")]
    [Authorize(Policy = InventoryPermissions.InventorySerialManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Recall(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RecallSerialCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/expire")]
    [Authorize(Policy = InventoryPermissions.InventorySerialManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ExpireSerialCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = InventoryPermissions.InventorySerialManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseSerialCommand(id), cancellationToken);
        return NoContent();
    }
}
