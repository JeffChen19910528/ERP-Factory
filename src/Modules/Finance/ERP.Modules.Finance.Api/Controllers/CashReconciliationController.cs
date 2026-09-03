using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Cash.Commands.CompleteCashReconciliation;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashReconciliation;
using ERP.Modules.Finance.Application.Cash.Commands.ToggleCashReconciliationLine;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashReconciliationById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Reconciles one Cash Account's own Posted, not-yet-reconciled Cash Transactions against an externally
/// supplied Statement Balance (docs/specifications/usecases/finance/CashManagement.md, "Cash
/// Reconciliation").
/// </summary>
[Route("api/v1/finance/cash-reconciliations")]
public sealed class CashReconciliationController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceCashReconciliationRead)]
    [ProducesResponseType(typeof(ApiResponse<CashReconciliationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCashReconciliationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceCashReconciliationCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateCashReconciliationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateCashReconciliationCommand(request.CashAccountId, request.StatementDate, request.StatementBalance), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/lines/{cashTransactionId:guid}/toggle")]
    [Authorize(Policy = FinancePermissions.FinanceCashReconciliationUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ToggleLine(Guid id, Guid cashTransactionId, CancellationToken cancellationToken)
    {
        await sender.Send(new ToggleCashReconciliationLineCommand(id, cashTransactionId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = FinancePermissions.FinanceCashReconciliationComplete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CompleteCashReconciliationCommand(id), cancellationToken);
        return NoContent();
    }
}
