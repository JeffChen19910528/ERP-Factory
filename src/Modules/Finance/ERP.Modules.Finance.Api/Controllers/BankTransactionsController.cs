using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankDeposit;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankFee;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankInterest;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankTransfer;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankWithdrawal;
using ERP.Modules.Finance.Application.Bank.Commands.ReverseBankTransaction;
using ERP.Modules.Finance.Application.Bank.Commands.SubmitBankTransaction;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankRegister;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankTransactionById;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankTransactions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Bank Deposit/Withdrawal/Transfer/Fee/Interest all create one or two Bank Transactions posting through
/// Voucher's own existing pipeline (docs/specifications/usecases/finance/BankManagement.md). Approve/Reject
/// are never Finance-specific actions here - the Workflow module's own generic
/// PATCH /api/v1/core/workflow/{id}/approve|reject endpoints are the only path, mirroring Cash exactly.
/// </summary>
[Route("api/v1/finance/bank-transactions")]
public sealed class BankTransactionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BankTransactionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? bankAccountId, [FromQuery] string? transactionType,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchBankTransactionsQuery(currentUser.RequireCompanyId(), parameters, bankAccountId, transactionType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("register")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<BankRegisterDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(
        [FromQuery] Guid? bankAccountId, [FromQuery] DateOnly? dateFrom, [FromQuery] DateOnly? dateTo, [FromQuery] string? transactionType,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new GetBankRegisterQuery(currentUser.RequireCompanyId(), bankAccountId, dateFrom, dateTo, transactionType), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionRead)]
    [ProducesResponseType(typeof(ApiResponse<BankTransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBankTransactionByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("deposits")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateDeposit(CreateBankDepositRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankDepositCommand(
                request.TransactionNumber, request.BankAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("withdrawals")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateWithdrawal(CreateBankWithdrawalRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankWithdrawalCommand(
                request.TransactionNumber, request.BankAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("transfers")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTransfer(CreateBankTransferRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankTransferCommand(
                request.TransactionNumber, request.SourceBankAccountId, request.DestinationBankAccountId, request.Amount,
                request.TransactionDate, request.FiscalPeriodId, request.Description),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("fees")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateFee(CreateBankFeeRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankFeeCommand(
                request.TransactionNumber, request.BankAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("interest")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateInterest(CreateBankInterestRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBankInterestCommand(
                request.TransactionNumber, request.BankAccountId, request.Amount, request.TransactionDate, request.FiscalPeriodId,
                request.Description, request.CounterpartAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitBankTransactionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceBankTransactionReverse)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Reverse(Guid id, ReverseBankTransactionRequest request, CancellationToken cancellationToken)
    {
        var reversalId = await sender.Send(new ReverseBankTransactionCommand(id, request.ReversalTransactionDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = reversalId }, ApiResponse<Guid>.Ok(reversalId));
    }
}
