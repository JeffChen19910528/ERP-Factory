using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CancelPurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CompletePurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CreatePurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.SubmitPurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.GetPurchaseReturnById;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.GetRemainingGoodsReceiptLines;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// There is no direct "approve"/"reject" endpoint here by design: Submit starts a Workflow approval instance
/// and the decision is applied entirely by PurchaseReturnWorkflowOutcomeHandler. Unlike every prior Purchase
/// document, Approval alone does not post to Inventory - `POST /{id}/complete` is the distinct, explicit
/// action that does, since this feature's own status list keeps Approved and Returned independently
/// observable (see PurchaseReturnWorkflowOutcomeHandler's own doc comment).
/// </summary>
[Route("api/v1/purchase/purchase-returns")]
public sealed class PurchaseReturnsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PurchaseReturnDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? goodsReceiptId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPurchaseReturnsQuery(currentUser.RequireCompanyId(), parameters, goodsReceiptId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPurchaseReturnByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePurchaseReturnRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreatePurchaseReturnCommand(
            request.GoodsReceiptId, request.ReturnReason, request.ReturnDate, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitPurchaseReturnCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Approved -> Returned: posts one Inventory Issue transaction per line, then transitions the
    /// status. See CompletePurchaseReturnCommand's own doc comment.</summary>
    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompletePurchaseReturnCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelPurchaseReturnCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>Nested under the owning Goods Receipt's own route prefix - a Receiver's view of how much
    /// of a Received Goods Receipt remains returnable (Partial Return / Multiple Returns / Remaining
    /// Quantity). No separate permission - a read operation over data the caller can already individually
    /// read via Purchase.PurchaseReturn.Read.</summary>
    [HttpGet("/api/v1/purchase/goods-receipts/{goodsReceiptId:guid}/remaining-return-lines")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseReturnRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RemainingGoodsReceiptLineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRemainingReturnLines(Guid goodsReceiptId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRemainingGoodsReceiptLinesQuery(goodsReceiptId), cancellationToken);
        return Success(result);
    }
}
