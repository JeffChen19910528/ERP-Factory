using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Api.Contracts;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CancelSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CreateSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.ReviseSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.SubmitSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.CompareSupplierQuotations;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.GetSupplierQuotationById;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.SearchSupplierQuotations;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Purchase.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Purchase.Api.Controllers;

/// <summary>
/// There is no Accept/Reject endpoint here by design: Submit starts a Workflow approval instance (see
/// SubmitSupplierQuotationCommandHandler) and the approve/reject decision is made through the Workflow
/// module's own API, exactly like PurchaseRequestsController's own precedent.
/// </summary>
[Route("api/v1/purchase/supplier-quotations")]
public sealed class SupplierQuotationsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupplierQuotationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? rfqId, [FromQuery] Guid? supplierId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchSupplierQuotationsQuery(currentUser.RequireCompanyId(), parameters, rfqId, supplierId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationRead)]
    [ProducesResponseType(typeof(ApiResponse<SupplierQuotationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSupplierQuotationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSupplierQuotationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSupplierQuotationCommand(
            request.RfqId, request.SupplierId, request.CurrencyId, request.ExchangeRate, request.ValidUntil,
            request.DeliveryLeadTimeDays, request.Incoterms, request.PaymentTerms, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitSupplierQuotationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelSupplierQuotationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/revise")]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationRevise)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Revise(Guid id, ReviseSupplierQuotationRequest request, CancellationToken cancellationToken)
    {
        var newId = await sender.Send(new ReviseSupplierQuotationCommand(id, request.NewValidUntil), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = newId }, ApiResponse<Guid>.Ok(newId));
    }

    /// <summary>Nested under the owning RFQ's own route prefix - comparison is fundamentally an RFQ-scoped
    /// view, not a standalone resource (BA spec's "API Candidates" section). No separate permission - a
    /// read operation over data the caller can already individually read via Purchase.SupplierQuotation.Read.</summary>
    [HttpGet("/api/v1/purchase/rfqs/{rfqId:guid}/supplier-quotations/comparison")]
    [Authorize(Policy = PurchasePermissions.PurchaseSupplierQuotationRead)]
    [ProducesResponseType(typeof(ApiResponse<SupplierQuotationComparisonResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Compare(
        Guid rfqId, [FromQuery] decimal? priceWeight, [FromQuery] decimal? deliveryLeadTimeWeight, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CompareSupplierQuotationsQuery(rfqId, priceWeight, deliveryLeadTimeWeight), cancellationToken);
        return Success(result);
    }
}
