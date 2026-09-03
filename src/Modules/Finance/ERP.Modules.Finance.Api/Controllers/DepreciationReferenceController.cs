using ERP.BuildingBlocks.Api;
using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Finance.Api.Authorization;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationHistory;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationMethods;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Modules.Finance.Api.Controllers;

/// <summary>
/// Hosts the two small, cross-cutting read-only endpoints this sprint adds that do not belong to either
/// DepreciationSchedulesController or DepreciationRunsController alone - a new controller, per this sprint's
/// own instruction to avoid touching the already-shipped FixedAssetsController.cs (docs/specifications/
/// usecases/finance/DepreciationManagement.md).
/// </summary>
[Route("api/v1/finance")]
public sealed class DepreciationReferenceController(ISender sender) : ApiControllerBase
{
    [HttpGet("depreciation-methods")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationMethodRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DepreciationMethodMetadataDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMethods(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepreciationMethodsQuery(), cancellationToken);
        return Success(result);
    }

    [HttpGet("fixed-assets/{id:guid}/depreciation-history")]
    [Authorize(Policy = FinancePermissions.FinanceDepreciationScheduleRead)]
    [ProducesResponseType(typeof(ApiResponse<DepreciationHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDepreciationHistoryQuery(id), cancellationToken);
        return Success(result);
    }
}
