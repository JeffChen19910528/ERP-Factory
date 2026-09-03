using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CancelCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.RecordCustomerInvoiceCollection;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerInvoiceById;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerInvoices;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// AR owns customer receivables; AR creates accounting vouchers through Finance's own existing services; AR
/// never updates General Ledger directly (docs/specifications/usecases/finance/AccountsReceivable.md).
/// Approve/Reject are never AR-specific actions here - the Workflow module's own generic approve/reject
/// endpoints are the only path, gated by Workflow's own Workflow.Approve/Workflow.Reject policies.
/// </summary>
[Route("api/v1/finance/customer-invoices")]
public sealed class CustomerInvoicesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CustomerInvoiceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? customerId, [FromQuery] string? status,
        [FromQuery] string? collectionStatus, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchCustomerInvoicesQuery(currentUser.RequireCompanyId(), parameters, customerId, status, collectionStatus), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceRead)]
    [ProducesResponseType(typeof(ApiResponse<CustomerInvoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCustomerInvoiceByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCustomerInvoiceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCustomerInvoiceCommand(
                request.InvoiceNumber, request.CustomerId, request.InvoiceRequestId, request.ReceivableAccountId, request.FiscalPeriodId,
                request.InvoiceDate, request.DueDate, request.Description, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitCustomerInvoiceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/record-collection")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceRecordCollection)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RecordCollection(Guid id, RecordCustomerInvoiceCollectionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new RecordCustomerInvoiceCollectionCommand(id, request.Amount, request.CashAccountId, request.CollectionDate), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = FinancePermissions.FinanceCustomerInvoiceCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelCustomerInvoiceCommand(id), cancellationToken);
        return NoContent();
    }
}
