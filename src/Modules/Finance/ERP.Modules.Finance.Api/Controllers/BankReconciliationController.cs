using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Bank.Commands.CompleteBankReconciliation;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliation;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliationAdjustment;
using ERP.Modules.Finance.Application.Bank.Commands.MatchBankReconciliationLine;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankReconciliationById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Reconciles one Bank Account's own imported BankStatement against its Posted, not-yet-reconciled Bank
/// Transactions via auto-match plus manual match/adjustment (docs/specifications/usecases/finance/
/// BankManagement.md, "Bank Reconciliation").
/// </summary>
[Route("api/v1/finance/bank-reconciliations")]
public sealed class BankReconciliationController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceBankReconciliationRead)]
    [ProducesResponseType(typeof(ApiResponse<BankReconciliationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBankReconciliationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceBankReconciliationCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBankReconciliationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateBankReconciliationCommand(request.BankAccountId, request.StatementId), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/lines/{bankStatementLineId:guid}/match")]
    [Authorize(Policy = FinancePermissions.FinanceBankReconciliationMatch)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MatchLine(
        Guid id, Guid bankStatementLineId, MatchBankReconciliationLineRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new MatchBankReconciliationLineCommand(id, bankStatementLineId, request.BankTransactionId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/lines/{bankStatementLineId:guid}/adjust")]
    [Authorize(Policy = FinancePermissions.FinanceBankReconciliationAdjust)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AdjustLine(
        Guid id, Guid bankStatementLineId, CreateBankReconciliationAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var transactionId = await sender.Send(
            new CreateBankReconciliationAdjustmentCommand(
                id, bankStatementLineId, request.TransactionNumber, request.CounterpartAccountId, request.FiscalPeriodId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(transactionId));
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = FinancePermissions.FinanceBankReconciliationComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteBankReconciliationCommand(id), cancellationToken);
        return NoContent();
    }
}
