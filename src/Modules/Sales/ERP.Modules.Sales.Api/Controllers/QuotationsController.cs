using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.Quotations.Commands.CancelQuotation;
using ERP.Modules.Sales.Application.Quotations.Commands.ConvertQuotationToSalesOrder;
using ERP.Modules.Sales.Application.Quotations.Commands.CreateQuotation;
using ERP.Modules.Sales.Application.Quotations.Commands.SubmitQuotation;
using ERP.Modules.Sales.Application.Quotations.Dtos;
using ERP.Modules.Sales.Application.Quotations.Queries.GetQuotationById;
using ERP.Modules.Sales.Application.Quotations.Queries.SearchQuotations;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// There is no Approve/Reject endpoint here by design: Submit starts a Workflow approval instance
/// (see SubmitQuotationCommandHandler) and the approve/reject decision is made through the Workflow
/// module's own API (`PATCH /api/v1/core/workflow/{workflowInstanceId}/approve` or `/reject`, using
/// the `workflowInstanceId` returned on this Quotation's GetById response) - never here directly, per
/// docs/specifications/workflows/ApprovalWorkflow.md.
/// </summary>
[Route("api/v1/sales/quotations")]
public sealed class QuotationsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesQuotationRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<QuotationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchQuotationsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesQuotationRead)]
    [ProducesResponseType(typeof(ApiResponse<QuotationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetQuotationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesQuotationCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateQuotationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateQuotationCommand(
            request.Code, request.CustomerId, request.WarehouseId, request.CurrencyId, request.ExchangeRate,
            request.QuotationDate, request.ExpiryDate, request.SalespersonId, request.DepartmentId, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/submit")]
    [Authorize(Policy = SalesPermissions.SalesQuotationUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitQuotationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/convert")]
    [Authorize(Policy = SalesPermissions.SalesQuotationUpdate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Convert(Guid id, ConvertQuotationRequest request, CancellationToken cancellationToken)
    {
        var salesOrderId = await sender.Send(new ConvertQuotationToSalesOrderCommand(id, request.DeliveryDate), cancellationToken);
        return CreatedAtAction("GetById", "SalesOrders", new { id = salesOrderId }, ApiResponse<Guid>.Ok(salesOrderId));
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesQuotationUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelQuotationCommand(id), cancellationToken);
        return NoContent();
    }
}
