using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Api.Contracts;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsIssue;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.Modules.Inventory.Application.Transactions.Queries.GetStockBalance;
using ERP.Modules.Inventory.Application.Transactions.Queries.SearchInventoryTransactions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Inventory.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Inventory.Api.Controllers;

/// <summary>
/// The Inventory Stock Ledger's own public surface - Purchase's future Goods Receipt feature (and any
/// future consumer) calls `POST /receipts` through this API, never through a shared library or direct
/// repository/DbContext reference (module-boundary-standard.md). Named `Inventory.Transaction.*`, not
/// `Sales.Inventory.*` - this capability is a foundation for multiple future consumers, not built for one
/// consumer's own explicit requirement wording the way the pre-existing Reservation/Stock permissions were.
/// </summary>
[Route("api/v1/inventory/transactions")]
public sealed class InventoryTransactionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.InventoryTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<InventoryTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? productId, [FromQuery] Guid? warehouseId,
        [FromQuery] string? referenceType, [FromQuery] Guid? referenceId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchInventoryTransactionsQuery(currentUser.RequireCompanyId(), parameters, productId, warehouseId, referenceType, referenceId),
            cancellationToken);
        return Success(result);
    }

    [HttpPost("receipts")]
    [Authorize(Policy = InventoryPermissions.InventoryTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> PostGoodsReceipt(PostGoodsReceiptRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new PostGoodsReceiptCommand(
                request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber, request.BatchNumber,
                request.ExpirationDate, request.TransactionDate, request.ReferenceType, request.ReferenceId, request.Remark,
                request.SerialNumbers, request.UnitCost),
            cancellationToken);
        return CreatedAtAction(nameof(Search), null, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("issues")]
    [Authorize(Policy = InventoryPermissions.InventoryTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> PostGoodsIssue(PostGoodsIssueRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new PostGoodsIssueCommand(
                request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber, request.TransactionDate,
                request.ReferenceType, request.ReferenceId, request.Remark, request.BatchNumber, request.SerialNumbers),
            cancellationToken);
        return CreatedAtAction(nameof(Search), null, ApiResponse<Guid>.Ok(id));
    }

    /// <summary>Stock Balance Calculation - aggregated on-hand/reserved/available quantity across every
    /// lot for one Product/Warehouse.</summary>
    [HttpGet("/api/v1/inventory/stock/balance")]
    [Authorize(Policy = InventoryPermissions.InventoryTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<StockBalanceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStockBalance([FromQuery] Guid productId, [FromQuery] Guid warehouseId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetStockBalanceQuery(currentUser.RequireCompanyId(), productId, warehouseId), cancellationToken);
        return Success(result);
    }
}
