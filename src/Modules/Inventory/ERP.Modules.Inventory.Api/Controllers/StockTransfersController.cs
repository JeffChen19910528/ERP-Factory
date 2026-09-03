using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CancelStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CompleteStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CreateStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.SubmitStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Dtos;
using ERP.Modules.Inventory.Application.StockTransfers.Queries.GetStockTransferById;
using ERP.Modules.Inventory.Application.StockTransfers.Queries.SearchStockTransfers;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// There is no direct "approve"/"reject" endpoint here by design: Submit starts a Workflow approval instance
/// and the decision is applied entirely by StockTransferWorkflowOutcomeHandler. Approval alone does not post
/// to Inventory - `POST /{id}/complete` is the distinct, explicit action that does (posting one Issue and
/// one Receipt per line), mirroring StockAdjustmentsController/CycleCountPlansController exactly.
/// </summary>
[Route("api/v1/inventory/stock-transfers")]
public sealed class StockTransfersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StockTransferDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchStockTransfersQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferRead)]
    [ProducesResponseType(typeof(ApiResponse<StockTransferDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetStockTransferByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateStockTransferRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateStockTransferCommand(
                request.SourceWarehouseId, request.DestinationWarehouseId, request.TransferReason, request.TransferDate,
                request.Remark, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitStockTransferCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Approved -> Completed: posts one Inventory Issue at the Source Warehouse and one Inventory
    /// Receipt at the Destination Warehouse per line, then transitions the status. See
    /// CompleteStockTransferCommand's own doc comment.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteStockTransferCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = InventoryPermissions.InventoryStockTransferCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelStockTransferCommand(id), cancellationToken);
        return NoContent();
    }
}
