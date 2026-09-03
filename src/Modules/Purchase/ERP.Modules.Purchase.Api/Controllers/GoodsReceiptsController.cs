using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CancelGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CreateGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.RecordGoodsReceiptInspection;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.SubmitGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.GetGoodsReceiptById;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.GetRemainingPurchaseOrderLines;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// There is no "mark Received" endpoint here by design: Submit starts a Workflow approval instance (see
/// SubmitGoodsReceiptCommandHandler) and the approve/reject decision - including the Inventory posting a
/// final Approved outcome triggers - is applied entirely by GoodsReceiptWorkflowOutcomeHandler, exactly
/// like every prior Purchase document's own precedent.
/// </summary>
[Route("api/v1/purchase/goods-receipts")]
public sealed class GoodsReceiptsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<GoodsReceiptDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? purchaseOrderId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchGoodsReceiptsQuery(currentUser.RequireCompanyId(), parameters, purchaseOrderId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptRead)]
    [ProducesResponseType(typeof(ApiResponse<GoodsReceiptDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetGoodsReceiptByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateGoodsReceiptRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateGoodsReceiptCommand(
            request.PurchaseOrderId, request.ReceiverId, request.ReceiverName, request.ReceiptDate, request.Remark,
            request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/inspection")]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptCreate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RecordInspection(Guid id, RecordGoodsReceiptInspectionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RecordGoodsReceiptInspectionCommand(id, request.InspectionStatus), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitGoodsReceiptCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelGoodsReceiptCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Nested under the owning Purchase Order's own route prefix - a Receiver's view of how much
    /// of an Approved Purchase Order remains to be received (Partial Receipt / Multiple Receipts /
    /// Remaining Quantity). No separate permission - a read operation over data the caller can already
    /// individually read via Purchase.GoodsReceipt.Read.</summary>
    [HttpGet("/api/v1/purchase/purchase-orders/{purchaseOrderId:guid}/remaining-lines")]
    [Authorize(Policy = PurchasePermissions.PurchaseGoodsReceiptRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RemainingPurchaseOrderLineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRemainingLines(Guid purchaseOrderId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRemainingPurchaseOrderLinesQuery(purchaseOrderId), cancellationToken);
        return Success(result);
    }
}
