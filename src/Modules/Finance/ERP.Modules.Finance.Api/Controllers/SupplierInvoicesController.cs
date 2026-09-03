using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.CancelSupplierInvoice;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierInvoice;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.RecordSupplierInvoicePayment;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierInvoice;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetSupplierInvoiceById;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierInvoices;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// AP owns supplier liabilities; AP creates accounting vouchers through Finance's own existing services; AP
/// never updates General Ledger directly (docs/specifications/usecases/finance/AccountsPayable.md). Approve/
/// Reject are never AP-specific actions here - Workflow's own generic approve/reject endpoints are the only
/// path, mirroring Voucher's own precedent exactly.
/// </summary>
[Route("api/v1/finance/supplier-invoices")]
public sealed class SupplierInvoicesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<SupplierInvoiceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? supplierId, [FromQuery] string? status,
        [FromQuery] string? paymentStatus, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchSupplierInvoicesQuery(currentUser.RequireCompanyId(), parameters, supplierId, status, paymentStatus), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceRead)]
    [ProducesResponseType(typeof(ApiResponse<SupplierInvoiceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSupplierInvoiceByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateSupplierInvoiceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateSupplierInvoiceCommand(
                request.InvoiceNumber, request.SupplierId, request.PurchaseOrderId, request.GoodsReceiptId, request.PayableAccountId,
                request.FiscalPeriodId, request.InvoiceDate, request.DueDate, request.Description, request.Lines),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitSupplierInvoiceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/record-payment")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceRecordPayment)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RecordPayment(Guid id, RecordSupplierInvoicePaymentRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new RecordSupplierInvoicePaymentCommand(id, request.Amount, request.CashAccountId, request.PaymentDate), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = FinancePermissions.FinanceSupplierInvoiceCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelSupplierInvoiceCommand(id), cancellationToken);
        return NoContent();
    }
}
