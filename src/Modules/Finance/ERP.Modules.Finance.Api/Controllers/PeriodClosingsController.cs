using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Closing.Commands.CreatePeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Queries.GetPeriodClosingById;
using ERP.Modules.Finance.Application.Closing.Queries.RunClosingReadinessQuery;
using ERP.Modules.Finance.Application.Closing.Queries.SearchPeriodClosings;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Financial Closing's own Period-level orchestration - never creates a Journal Entry/Voucher, only ever
/// orchestrates the pre-existing FiscalYear.CloseFiscalPeriod/ReopenFiscalPeriod once Approved
/// (docs/specifications/usecases/finance/FinancialClosing.md). Approve/Reject are Workflow's own generic
/// endpoints - no Finance-side approve/reject permission exists here, mirroring every prior Phase 7 sprint's
/// own precedent. The Closing Readiness preview lives on this controller (not a separate one) since it is
/// scoped one-to-one with a FiscalPeriod, the same resource this controller already owns.
/// </summary>
[Route("api/v1/finance")]
public sealed class PeriodClosingsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("period-closings")]
    [Authorize(Policy = FinancePermissions.FinancePeriodClosingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PeriodClosingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fiscalPeriodId, [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchPeriodClosingsQuery(currentUser.RequireCompanyId(), parameters, fiscalPeriodId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("period-closings/{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinancePeriodClosingRead)]
    [ProducesResponseType(typeof(ApiResponse<PeriodClosingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPeriodClosingByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("period-closings")]
    [Authorize(Policy = FinancePermissions.FinancePeriodClosingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePeriodClosingRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreatePeriodClosingCommand(request.FiscalPeriodId, request.ClosingType, request.Reason), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    /// <summary>Security review fix (2026-08-28): split from a single generic Submit action into two
    /// distinct, distinctly-permissioned endpoints - Reopen is the more sensitive action (mirroring
    /// FiscalPeriod.Reopen's own already-established stricter permission relative to Close/Lock) and must not
    /// share a permission with the routine Close submission. The Handler independently asserts the loaded
    /// row's own ClosingType matches the endpoint used (CLOSING_TYPE_ENDPOINT_MISMATCH), so this is not merely
    /// cosmetic route separation.</summary>
    [HttpPost("period-closings/{id:guid}/submit-close")]
    [Authorize(Policy = FinancePermissions.FinancePeriodClosingSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitClose(Guid id, SubmitPeriodClosingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new SubmitPeriodClosingCommand(
                id, request.Overrides?.Select(o => new ChecklistOverrideInput(o.ChecklistItemId, o.OverrideJustification)).ToList(),
                global::ERP.Modules.Finance.Domain.Closing.ClosingType.PeriodClose),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("period-closings/{id:guid}/submit-reopen")]
    [Authorize(Policy = FinancePermissions.FinancePeriodClosingSubmitReopen)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitReopen(Guid id, SubmitPeriodClosingRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new SubmitPeriodClosingCommand(
                id, request.Overrides?.Select(o => new ChecklistOverrideInput(o.ChecklistItemId, o.OverrideJustification)).ToList(),
                global::ERP.Modules.Finance.Domain.Closing.ClosingType.PeriodReopen),
            cancellationToken);
        return NoContent();
    }

    [HttpGet("fiscal-periods/{id:guid}/closing-readiness")]
    [Authorize(Policy = FinancePermissions.FinanceClosingReadinessRead)]
    [ProducesResponseType(typeof(ApiResponse<ClosingReadinessDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClosingReadiness(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RunClosingReadinessQuery(id), cancellationToken);
        return Success(result);
    }
}
