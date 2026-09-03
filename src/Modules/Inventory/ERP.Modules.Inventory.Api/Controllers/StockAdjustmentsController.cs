using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CancelStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CompleteStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CreateStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.SubmitStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Dtos;
using ERP.Modules.Inventory.Application.StockAdjustments.Queries.GetStockAdjustmentById;
using ERP.Modules.Inventory.Application.StockAdjustments.Queries.SearchStockAdjustments;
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
/// and the decision is applied entirely by StockAdjustmentWorkflowOutcomeHandler. Approval alone does not
/// post to Inventory - `POST /{id}/complete` is the distinct, explicit action that does, mirroring
/// CycleCountPlansController exactly.
/// </summary>
[Route("api/v1/inventory/stock-adjustments")]
public sealed class StockAdjustmentsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StockAdjustmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchStockAdjustmentsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentRead)]
    [ProducesResponseType(typeof(ApiResponse<StockAdjustmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetStockAdjustmentByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateStockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateStockAdjustmentCommand(request.Reason, request.ReferenceDocumentType, request.ReferenceDocumentId, request.Remark, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitStockAdjustmentCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Approved -> Completed: posts one Inventory Adjustment per line, then transitions the
    /// status. See CompleteStockAdjustmentCommand's own doc comment.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteStockAdjustmentCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = InventoryPermissions.InventoryStockAdjustmentCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelStockAdjustmentCommand(id), cancellationToken);
        return NoContent();
    }
}
