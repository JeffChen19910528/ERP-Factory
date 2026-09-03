using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetLedgerBalances;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetTrialBalance;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetBalanceSheet;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetCashFlowStatement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Finance.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Ledger Balances and the Trial Balance - both computed/incrementally-maintained reads, never a write
/// surface (docs/specifications/usecases/finance/GeneralLedger.md, Business Rule 7/8).
/// </summary>
[Route("api/v1/finance")]
public sealed class LedgerBalancesController(ISender sender) : ApiControllerBase
{
    [HttpGet("ledger-balances")]
    [Authorize(Policy = FinancePermissions.FinanceLedgerBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<LedgerBalanceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLedgerBalances(
        [FromQuery] Guid? accountId, [FromQuery] Guid? fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLedgerBalancesQuery(accountId, fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    [HttpGet("trial-balance")]
    [Authorize(Policy = FinancePermissions.FinanceLedgerBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<TrialBalanceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTrialBalance([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTrialBalanceQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    [HttpGet("income-statement-summary")]
    [Authorize(Policy = FinancePermissions.FinanceLedgerBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<IncomeStatementSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIncomeStatementSummary([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetIncomeStatementSummaryQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    /// <summary>Financial Reports sprint (docs/specifications/usecases/finance/FinancialReports.md) - the
    /// Asset/Liability/Equity as-of-Period snapshot.</summary>
    [HttpGet("balance-sheet")]
    [Authorize(Policy = FinancePermissions.FinanceLedgerBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<BalanceSheetDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBalanceSheet([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBalanceSheetQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    /// <summary>Financial Reports sprint (docs/specifications/usecases/finance/FinancialReports.md) - the
    /// Indirect Method Cash Flow Statement.</summary>
    [HttpGet("cash-flow-statement")]
    [Authorize(Policy = FinancePermissions.FinanceLedgerBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<CashFlowStatementDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCashFlowStatement([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCashFlowStatementQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }
}
