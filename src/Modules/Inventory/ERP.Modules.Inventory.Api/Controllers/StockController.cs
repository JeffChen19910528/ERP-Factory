using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Stock.Commands.ReceiveStock;
using ERP.Modules.Inventory.Application.Stock.Dtos;
using ERP.Modules.Inventory.Application.Stock.Queries.GetInventoryDashboard;
using ERP.Modules.Inventory.Application.Stock.Queries.GetProductStock;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

[Route("api/v1/inventory/stock")]
public sealed class StockController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    /// <summary>Backs the "Warehouse Allocation View" / "Lot / Batch Selection" frontend pages.</summary>
    [HttpGet("products/{productId:guid}")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<StockItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProductStock(Guid productId, [FromQuery] Guid? warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProductStockQuery(currentUser.RequireCompanyId(), productId, warehouseId), cancellationToken);
        return Success(result);
    }

    /// <summary>Administrative bypass of the normal Purchase/Manufacturing-driven receipt flow (which
    /// does not exist yet) - see ReceiveStockCommand's doc comment. Gated by the same Override
    /// permission as allocation rollback since both are "outside the normal flow" actions.</summary>
    [HttpPost("receive")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryOverride)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Receive(ReceiveStockRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new ReceiveStockCommand(
            request.ProductId, request.WarehouseId, request.LotNumber, request.BatchNumber, request.ExpirationDate,
            request.ReceivedDate, request.Quantity), cancellationToken);
        return CreatedAtAction(nameof(GetProductStock), new { productId = request.ProductId }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet("/api/v1/inventory/dashboard")]
    [Authorize(Policy = InventoryPermissions.SalesInventoryRead)]
    [ProducesResponseType(typeof(ApiResponse<InventoryDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetInventoryDashboardQuery(currentUser.RequireCompanyId()), cancellationToken);
        return Success(result);
    }
}
