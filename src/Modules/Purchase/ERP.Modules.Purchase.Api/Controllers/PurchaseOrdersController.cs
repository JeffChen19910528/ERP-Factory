using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CancelPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreatePurchaseOrderFromSupplierQuotation;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.RevisePurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.SubmitPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.GetOutstandingSupplierQuotationLines;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.GetPurchaseOrderById;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// There is no Approve/Reject endpoint here by design: Submit starts a Workflow approval instance (see
/// SubmitPurchaseOrderCommandHandler) and the approve/reject decision is made through the Workflow module's
/// own API, exactly like SupplierQuotationsController's/PurchaseRequestsController's own precedent.
/// </summary>
[Route("api/v1/purchase/purchase-orders")]
public sealed class PurchaseOrdersController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PurchaseOrderDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? supplierId, [FromQuery] Guid? sourceSupplierQuotationId,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchPurchaseOrdersQuery(currentUser.RequireCompanyId(), parameters, supplierId, sourceSupplierQuotationId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<PurchaseOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPurchaseOrderByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePurchaseOrderFromSupplierQuotationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreatePurchaseOrderFromSupplierQuotationCommand(
            request.SupplierQuotationId, request.ExpectedDeliveryDate, request.Incoterms, request.PaymentTerms,
            request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("manual")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateManual(CreateManualPurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateManualPurchaseOrderCommand(
            request.SupplierId, request.CurrencyId, request.ExchangeRate, request.ExpectedDeliveryDate,
            request.Incoterms, request.PaymentTerms, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitPurchaseOrderCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelPurchaseOrderCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revise")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderRevise)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Revise(Guid id, RevisePurchaseOrderRequest request, CancellationToken cancellationToken)
    {
        var newId = await sender.Send(new RevisePurchaseOrderCommand(id, request.NewExpectedDeliveryDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newId }, ApiResponse<Guid>.Ok(newId));
    }

    /// <summary>Nested under the owning Supplier Quotation's own route prefix - a Buyer's view of how much
    /// of an Accepted Supplier Quotation remains available to order (Partial Order). No separate permission
    /// - a read operation over data the caller can already individually read via Purchase.PurchaseOrder.Read.</summary>
    [HttpGet("/api/v1/purchase/supplier-quotations/{supplierQuotationId:guid}/outstanding-lines")]
    [Authorize(Policy = PurchasePermissions.PurchasePurchaseOrderRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<OutstandingSupplierQuotationLineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOutstandingLines(Guid supplierQuotationId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOutstandingSupplierQuotationLinesQuery(supplierQuotationId), cancellationToken);
        return Success(result);
    }
}
