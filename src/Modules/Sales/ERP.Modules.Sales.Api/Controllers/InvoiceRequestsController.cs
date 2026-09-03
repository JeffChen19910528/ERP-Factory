using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.InvoiceRequests.Commands.CancelInvoiceRequest;
using ERP.Modules.Sales.Application.InvoiceRequests.Commands.CreateInvoiceRequest;
using ERP.Modules.Sales.Application.InvoiceRequests.Commands.SubmitInvoiceRequest;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using ERP.Modules.Sales.Application.InvoiceRequests.Queries.GetInvoiceRequestById;
using ERP.Modules.Sales.Application.InvoiceRequests.Queries.SearchInvoiceRequests;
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
/// (see SubmitInvoiceRequestCommandHandler) and the approve/reject decision is made through the
/// Workflow module's own API (`PATCH /api/v1/core/workflow/{workflowInstanceId}/approve` or `/reject`,
/// using the `workflowInstanceId` returned on this request's GetById response) - never here directly,
/// per docs/specifications/workflows/ApprovalWorkflow.md, the same pattern
/// QuotationsController/SalesReturnsController established.
/// </summary>
[Route("api/v1/sales/invoice-requests")]
public sealed class InvoiceRequestsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesInvoiceRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<InvoiceRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] Guid? customerId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchInvoiceRequestsQuery(currentUser.RequireCompanyId(), parameters, status, customerId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesInvoiceRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetInvoiceRequestByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesInvoiceRequestCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateInvoiceRequestRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateInvoiceRequestCommand(
            request.Code, request.SalesOrderId, request.ShipmentId, request.CurrencyId, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/submit")]
    [Authorize(Policy = SalesPermissions.SalesInvoiceRequestSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitInvoiceRequestCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesInvoiceRequestCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelInvoiceRequestCommand(id), cancellationToken);
        return NoContent();
    }
}
