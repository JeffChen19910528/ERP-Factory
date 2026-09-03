using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.CreateRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.ReverseRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.SubmitRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetExchangeGainLoss;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetForeignCurrencyBalances;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetRevaluationRunById;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetRevaluationStatus;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.PreviewRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.SearchRevaluationRuns;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>docs/specifications/usecases/finance/ExchangeDifferenceManagement.md. Post/Reject are never
/// exposed here - RevaluationRunWorkflowOutcomeHandler is the only caller of RevaluationRun.Post()/Reject(),
/// mirroring DepreciationRunsController's own "Workflow's generic approve/reject endpoints are the only path"
/// precedent (Business Rule 17). There is no update or delete endpoint anywhere in this feature (Business
/// Rules 12/14).</summary>
[Route("api/v1/finance")]
public sealed class RevaluationRunsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpPost("revaluation-runs/preview")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunPreview)]
    [ProducesResponseType(typeof(ApiResponse<RevaluationPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(PreviewRevaluationRunRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new PreviewRevaluationRunQuery(
                request.DifferenceType, request.FiscalPeriodId, request.RevaluationDate, request.ScopeType, request.ScopeCurrencyId,
                request.ScopeAccountIds ?? [], MapSettlements(request.Settlements)),
            cancellationToken);
        return Success(result);
    }

    [HttpPost("revaluation-runs")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateRevaluationRunRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateRevaluationRunCommand(
                request.DifferenceType, request.FiscalPeriodId, request.RevaluationDate, request.ScopeType, request.ScopeCurrencyId,
                request.ScopeAccountIds ?? [], MapSettlements(request.Settlements), request.ExchangeGainAccountId, request.ExchangeLossAccountId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet("revaluation-runs")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RevaluationRunDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] Guid? fiscalPeriodId,
        [FromQuery] string? differenceType, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchRevaluationRunsQuery(currentUser.RequireCompanyId(), parameters, status, fiscalPeriodId, differenceType),
            cancellationToken);
        return Success(result);
    }

    [HttpGet("revaluation-runs/{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunRead)]
    [ProducesResponseType(typeof(ApiResponse<RevaluationRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRevaluationRunByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("revaluation-runs/{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitRevaluationRunCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("revaluation-runs/{id:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunReverse)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reverse(Guid id, ReverseRevaluationRunRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReverseRevaluationRunCommand(id, request.ReversalReason, request.ReversalPostingDate), cancellationToken);
        return NoContent();
    }

    [HttpGet("revaluation-status")]
    [Authorize(Policy = FinancePermissions.FinanceRevaluationRunRead)]
    [ProducesResponseType(typeof(ApiResponse<RevaluationStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRevaluationStatus([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetRevaluationStatusQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    [HttpGet("foreign-currency-balances")]
    [Authorize(Policy = FinancePermissions.FinanceForeignCurrencyBalanceRead)]
    [ProducesResponseType(typeof(ApiResponse<ForeignCurrencyBalanceReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForeignCurrencyBalances(
        [FromQuery] Guid fiscalPeriodId, [FromQuery] DateOnly asOfDate, [FromQuery] Guid? currencyId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetForeignCurrencyBalancesQuery(fiscalPeriodId, asOfDate, currencyId), cancellationToken);
        return Success(result);
    }

    [HttpGet("exchange-gain-loss")]
    [Authorize(Policy = FinancePermissions.FinanceExchangeGainLossRead)]
    [ProducesResponseType(typeof(ApiResponse<ExchangeGainLossDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExchangeGainLoss([FromQuery] Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetExchangeGainLossQuery(fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    private static IReadOnlyList<RevaluationSettlementRequest> MapSettlements(IReadOnlyList<RevaluationSettlementItemRequest>? settlements) =>
        (settlements ?? []).Select(s => new RevaluationSettlementRequest(s.SettlementSourceType, s.SettlementReferenceId, s.BookingRateDate)).ToList();
}
