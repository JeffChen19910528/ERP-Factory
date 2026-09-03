using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationAdjustment;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Commands.ReverseDepreciationPeriod;
using ERP.Modules.Finance.Application.Depreciation.Commands.SuspendDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationScheduleById;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationSchedules;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// docs/specifications/usecases/finance/DepreciationManagement.md. Reversal is exposed here, not under
/// depreciation-runs - a Reversal targets one DepreciationSchedule's own Period (ReverseDepreciationPeriodCommand
/// takes DepreciationScheduleId/DepreciationSchedulePeriodId), not a DepreciationRun, matching this sprint's
/// own aggregate shape (a Run never stores its own VoucherId at the header level - only each Line/Period does).
/// </summary>
[Route("api/v1/finance/depreciation-schedules")]
public sealed class DepreciationSchedulesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DepreciationScheduleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? fixedAssetId, [FromQuery] Guid? assetCategoryId,
        [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchDepreciationSchedulesQuery(currentUser.RequireCompanyId(), parameters, fixedAssetId, assetCategoryId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleRead)]
    [ProducesResponseType(typeof(ApiResponse<DepreciationScheduleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepreciationScheduleByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateDepreciationScheduleRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateDepreciationScheduleCommand(
                request.FixedAssetId, request.Method, request.ResidualValue, request.UsefulLifeMonths, request.DepreciationRate,
                request.TotalProductionUnits, request.DepreciationStartDate, request.Frequency),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleSuspend)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Suspend(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SuspendDepreciationScheduleCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/adjustments")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleAdjust)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateAdjustment(Guid id, CreateDepreciationAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var periodId = await sender.Send(
            new CreateDepreciationAdjustmentCommand(id, request.Amount, request.Reason, request.PeriodDate), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(periodId));
    }

    [HttpPost("{id:guid}/periods/{periodId:guid}/reverse")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunReverse)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReversePeriod(Guid id, Guid periodId, ReverseDepreciationPeriodRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReverseDepreciationPeriodCommand(id, periodId, request.ReversalPostingDate), cancellationToken);
        return NoContent();
    }
}
