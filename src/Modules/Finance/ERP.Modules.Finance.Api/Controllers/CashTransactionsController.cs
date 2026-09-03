using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAdjustment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashPayment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashReceipt;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashTransfer;
using ERP.Modules.Finance.Application.Cash.Commands.ReverseCashTransaction;
using ERP.Modules.Finance.Application.Cash.Commands.SubmitCashTransaction;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashRegister;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashTransactionById;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashTransactions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Cash Receipt/Payment/Transfer/Adjustment all create one or two Cash Transactions posting through
/// Voucher's own existing pipeline (docs/specifications/usecases/finance/CashManagement.md). Approve/Reject
/// are never Finance-specific actions here - the Workflow module's own generic
/// PATCH /api/v1/core/workflow/{id}/approve|reject endpoints are the only path, mirroring Voucher exactly.
/// </summary>
[Route("api/v1/finance/cash-transactions")]
public sealed class CashTransactionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CashTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? cashAccountId, [FromQuery] string? transactionType,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchCashTransactionsQuery(currentUser.RequireCompanyId(), parameters, cashAccountId, transactionType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("register")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<CashRegisterDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(
        [FromQuery] Guid? cashAccountId, [FromQuery] DateOnly? dateFrom, [FromQuery] DateOnly? dateTo, [FromQuery] string? transactionType,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetCashRegisterQuery(currentUser.RequireCompanyId(), cashAccountId, dateFrom, dateTo, transactionType), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<CashTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCashTransactionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("receipts")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateReceipt(CreateCashReceiptRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashReceiptCommand(
                request.TransactionNumber, request.CashAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("payments")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreatePayment(CreateCashPaymentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashPaymentCommand(
                request.TransactionNumber, request.CashAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("transfers")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTransfer(CreateCashTransferRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashTransferCommand(
                request.TransactionNumber, request.SourceCashAccountId, request.DestinationCashAccountId, request.Amount,
                request.TransactionDate, request.FiscalPeriodId, request.Description),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("adjustments")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAdjustment(CreateCashAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashAdjustmentCommand(
                request.TransactionNumber, request.CashAccountId, request.Amount, request.IsIncrease, request.TransactionDate,
                request.FiscalPeriodId, request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitCashTransactionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceCashTransactionReverse)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Reverse(Guid id, ReverseCashTransactionRequest request, CancellationToken cancellationToken)
    {
        var reversalId = await sender.Send(new ReverseCashTransactionCommand(id, request.ReversalTransactionDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = reversalId }, ApiResponse<Guid>.Ok(reversalId));
    }
}
