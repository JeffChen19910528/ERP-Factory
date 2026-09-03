using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Costing.Commands.ChangeCostingMethod;
using ERP.Modules.Inventory.Application.Costing.Commands.CreateCostAdjustment;
using ERP.Modules.Inventory.Application.Costing.Commands.CreateCostingPolicy;
using ERP.Modules.Inventory.Application.Costing.Commands.RecalculateCost;
using ERP.Modules.Inventory.Application.Costing.Commands.UpdateStandardCost;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Queries.GetCostingPolicyById;
using ERP.Modules.Inventory.Application.Costing.Queries.GetCostingPolicyByProductWarehouse;
using ERP.Modules.Inventory.Application.Costing.Queries.GetCostLayers;
using ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValuation;
using ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValueHistory;
using ERP.Modules.Inventory.Application.Costing.Queries.SearchCostAdjustments;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.SharedKernel.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// Inventory Costing's own public surface - Cost Layer/Cost Adjustment have no controller of their own since
/// they are always addressed through a CostingPolicy's own Product/Warehouse (mirrors how Batch/Serial
/// Reservations are sub-resources of BatchesController/SerialsController rather than their own
/// top-level controller).
/// </summary>
[Route("api/v1/inventory/costing")]
public sealed class CostingController(ISender sender) : ApiControllerBase
{
    [HttpGet("policies/{id:guid}")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<CostingPolicyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPolicyById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCostingPolicyByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("policies")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<CostingPolicyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPolicyByProductWarehouse(
        [FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCostingPolicyByProductWarehouseQuery(productId, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpPost("policies")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePolicy(CreateCostingPolicyRequest request, CancellationToken cancellationToken)
    {
        var method = ParseMethod(request.Method);
        var id = await sender.Send(
            new CreateCostingPolicyCommand(request.ProductId, request.WarehouseId, method, request.StandardCost, request.CurrencyId), cancellationToken);
        return CreatedAtAction(nameof(GetPolicyById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("policies/{id:guid}/method")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangeMethod(Guid id, ChangeCostingMethodRequest request, CancellationToken cancellationToken)
    {
        var method = ParseMethod(request.Method);
        await sender.Send(new ChangeCostingMethodCommand(id, method, request.StandardCost), cancellationToken);
        return NoContent();
    }

    [HttpPut("policies/{id:guid}/standard-cost")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateStandardCost(Guid id, UpdateStandardCostRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateStandardCostCommand(id, request.StandardCost), cancellationToken);
        return NoContent();
    }

    [HttpPost("policies/{id:guid}/recalculate")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRecalculate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Recalculate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RecalculateCostCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("valuation")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<InventoryValuationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetValuation([FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetInventoryValuationQuery(productId, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpGet("layers")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<CostLayerDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLayers([FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCostLayersQuery(productId, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpGet("value-history")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<InventoryValueHistoryEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetValueHistory([FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetInventoryValueHistoryQuery(productId, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpGet("adjustments")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<CostAdjustmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchAdjustments([FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchCostAdjustmentsQuery(productId, warehouseId), cancellationToken);
        return Success(result);
    }

    [HttpPost("adjustments")]
    [Authorize(Policy = InventoryPermissions.InventoryCostingAdjust)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAdjustment(CreateCostAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCostAdjustmentCommand(request.ProductId, request.WarehouseId, request.Amount, request.Reason, request.AdjustedAt, request.CurrencyId),
            cancellationToken);
        return CreatedAtAction(nameof(SearchAdjustments), new { productId = request.ProductId, warehouseId = request.WarehouseId }, ApiResponse<Guid>.Ok(id));
    }

    private static CostingMethod ParseMethod(string method)
    {
        if (!Enum.TryParse<CostingMethod>(method, ignoreCase: true, out var parsed))
        {
            throw new DomainException("COSTING_METHOD_INVALID", $"'{method}' is not a valid Costing Method.");
        }

        return parsed;
    }
}
