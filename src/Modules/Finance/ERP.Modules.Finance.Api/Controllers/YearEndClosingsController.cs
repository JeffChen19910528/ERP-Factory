using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Closing.Commands.CreateYearEndClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitYearEndClosing;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Queries.GetYearEndClosingById;
using ERP.Modules.Finance.Application.Closing.Queries.RunYearEndClosingReadinessQuery;
using ERP.Modules.Finance.Application.Closing.Queries.SearchYearEndClosings;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Financial Closing's own Year-level orchestration - the structural mirror of PeriodClosingsController
/// (docs/specifications/usecases/finance/FinancialClosing.md). Approve/Reject are Workflow's own generic
/// endpoints - no Finance-side approve/reject permission exists here.
/// </summary>
[Route("api/v1/finance")]
public sealed class YearEndClosingsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("year-end-closings")]
    [Authorize(Policy = FinancePermissions.FinanceYearEndClosingRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<YearEndClosingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fiscalYearId, [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchYearEndClosingsQuery(currentUser.RequireCompanyId(), parameters, fiscalYearId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("year-end-closings/{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceYearEndClosingRead)]
    [ProducesResponseType(typeof(ApiResponse<YearEndClosingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetYearEndClosingByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("year-end-closings")]
    [Authorize(Policy = FinancePermissions.FinanceYearEndClosingCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateYearEndClosingRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateYearEndClosingCommand(request.FiscalYearId, request.ClosingType, request.Reason), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    /// <summary>Security review fix (2026-08-28): split from a single generic Submit action into two
    /// distinct, distinctly-permissioned endpoints, mirroring PeriodClosingsController's own identical fix -
    /// Reopen is the more sensitive action and must not share a permission with the routine Close submission.</summary>
    [HttpPost("year-end-closings/{id:guid}/submit-close")]
    [Authorize(Policy = FinancePermissions.FinanceYearEndClosingSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitClose(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitYearEndClosingCommand(id, global::ERP.Modules.Finance.Domain.Closing.ClosingType.YearClose), cancellationToken);
        return NoContent();
    }

    [HttpPost("year-end-closings/{id:guid}/submit-reopen")]
    [Authorize(Policy = FinancePermissions.FinanceYearEndClosingSubmitReopen)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SubmitReopen(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitYearEndClosingCommand(id, global::ERP.Modules.Finance.Domain.Closing.ClosingType.YearReopen), cancellationToken);
        return NoContent();
    }

    [HttpGet("fiscal-years/{id:guid}/closing-readiness")]
    [Authorize(Policy = FinancePermissions.FinanceClosingReadinessRead)]
    [ProducesResponseType(typeof(ApiResponse<YearEndClosingReadinessDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClosingReadiness(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RunYearEndClosingReadinessQuery(id), cancellationToken);
        return Success(result);
    }
}
