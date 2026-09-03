using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Api.Contracts;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationRunById;
using ERP.Modules.Finance.Application.Depreciation.Queries.PreviewDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationRuns;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>docs/specifications/usecases/finance/DepreciationManagement.md. Post/Reject are never exposed
/// here - DepreciationRunWorkflowOutcomeHandler is the only caller of DepreciationRun.Post()/Reject(),
/// mirroring FixedAssetsController's own "Workflow's generic approve/reject endpoints are the only path"
/// precedent. Period Reversal is exposed under DepreciationSchedulesController instead - see that
/// controller's own doc comment.</summary>
[Route("api/v1/finance/depreciation-runs")]
public sealed class DepreciationRunsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpPost("preview")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunPreview)]
    [ProducesResponseType(typeof(ApiResponse<DepreciationRunPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(PreviewDepreciationRunRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new PreviewDepreciationRunQuery(
                request.FiscalPeriodId, request.RunDate, request.ScopeType, request.ScopeAssetCategoryId, request.ScopeAssetIds ?? [],
                request.ActualUnitsProducedByAssetId),
            cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateDepreciationRunRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateDepreciationRunCommand(
                request.FiscalPeriodId, request.RunDate, request.ScopeType, request.ScopeAssetCategoryId, request.ScopeAssetIds ?? [],
                request.ActualUnitsProducedByAssetId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpGet]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DepreciationRunDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, [FromQuery] Guid? fiscalPeriodId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchDepreciationRunsQuery(currentUser.RequireCompanyId(), parameters, status, fiscalPeriodId), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunRead)]
    [ProducesResponseType(typeof(ApiResponse<DepreciationRunDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepreciationRunByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationRunSubmit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SubmitDepreciationRunCommand(id), cancellationToken);
        return NoContent();
    }
}
