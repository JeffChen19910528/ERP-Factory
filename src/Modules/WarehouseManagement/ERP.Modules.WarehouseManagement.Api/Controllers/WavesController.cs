using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.CancelWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.ChangeWavePriority;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.CreateWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.GenerateWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.ReleaseWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveById;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveConsolidatedLines;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveRoute;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveZonePickView;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.SearchWaves;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Wave Picking - a pure grouping-and-release layer over already-existing Pick Lists (docs/specifications/
/// usecases/warehouse/WavePicking.md). Release may also arrive via an RF scan of a Wave's own printed label,
/// re-dispatching to the exact same ReleaseWaveCommand this controller's own Release action calls
/// (WaveRfScanConfirmationHandler). No Workflow approval - direct, permission-gated actions (Business Rule
/// 11). Wave Completion has no controller action at all - it is only ever derived automatically by
/// WaveCompletionEventHandler (Business Rule 7).
/// </summary>
[Route("api/v1/warehouse-management/waves")]
public sealed class WavesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<WaveDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] WaveStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchWavesQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<WaveDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWaveByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/consolidated-lines")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WaveConsolidatedLineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConsolidatedLines(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWaveConsolidatedLinesQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/zone-pick-view")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WaveZoneGroupDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetZonePickView(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWaveZonePickViewQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/route")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WaveRouteLineDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoute(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWaveRouteQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<WaveHistoryEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWaveHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateWaveRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateWaveCommand(request.WarehouseId, request.PickListIds, request.Priority, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("generate")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveGenerate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Generate(GenerateWaveRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new GenerateWaveCommand(request.WarehouseId, request.MaxPickLists, request.Priority, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/priority")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveChangePriority)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePriority(Guid id, ChangeWavePriorityRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ChangeWavePriorityCommand(id, request.Priority), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/release")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveRelease)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ReleaseWaveCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementWaveCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelWaveCommand(id), cancellationToken);
        return NoContent();
    }
}
