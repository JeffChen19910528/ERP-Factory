using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Batches.Commands.CloseBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.CreateBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.ExpireBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.QuarantineBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.RecallBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.ReleaseBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.UpdateBatchDetails;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchAvailability;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchById;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchHistory;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchReservations;
using ERP.Modules.Inventory.Application.Batches.Queries.SearchBatches;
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
/// Batch Management's own public surface - mirrors LotsController exactly (no Workflow/Attachment
/// integration, no posting responsibility of its own; every status transition is a direct action, and
/// Availability/History/Reservations are pure reads over StockItem/InventoryTransaction/
/// InventoryReservation).
/// </summary>
[Route("api/v1/inventory/batches")]
public sealed class BatchesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryBatchRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BatchDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? productId, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchBatchesQuery(currentUser.RequireCompanyId(), parameters, productId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchRead)]
    [ProducesResponseType(typeof(ApiResponse<BatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBatchByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/availability")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchRead)]
    [ProducesResponseType(typeof(ApiResponse<BatchAvailabilityDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAvailability(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBatchAvailabilityQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<InventoryTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBatchHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/reservations")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<BatchReservationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservations(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBatchReservationsQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventoryBatchCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBatchRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBatchCommand(request.ProductId, request.BatchNumber, request.LotId, request.ManufacturingDate, request.ExpirationDate, request.SupplierBatchNumber, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateDetails(Guid id, UpdateBatchDetailsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateBatchDetailsCommand(id, request.LotId, request.ManufacturingDate, request.ExpirationDate, request.SupplierBatchNumber, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/quarantine")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Quarantine(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new QuarantineBatchCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/release")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ReleaseBatchCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/recall")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Recall(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RecallBatchCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/expire")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Expire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ExpireBatchCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = InventoryPermissions.InventoryBatchManageStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CloseBatchCommand(id), cancellationToken);
        return NoContent();
    }
}
