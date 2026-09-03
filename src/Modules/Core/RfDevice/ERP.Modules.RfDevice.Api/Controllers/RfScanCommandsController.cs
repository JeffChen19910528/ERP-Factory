using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Api.Contracts;
using ERP.Modules.RfDevice.Application.ScanCommands.Commands.SubmitScanCommand;
using ERP.Modules.RfDevice.Application.ScanCommands.Commands.SyncScanCommands;
using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
using ERP.Modules.RfDevice.Application.ScanCommands.Queries.GetScanCommandById;
using ERP.Modules.RfDevice.Application.ScanCommands.Queries.SearchScanCommands;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RfScanCommandStatus = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommandStatus;
using ERP.Modules.RfDevice.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.RfDevice.Api.Controllers;

/// <summary>
/// "RF only dispatches commands" - Submit/Sync never call any other module; a successful parse only
/// raises RfScanCommandDispatched for a future subscriber (Business Rule 7,
/// docs/specifications/usecases/core/RfDeviceFoundation.md). Sync is the Offline Queue flush - a
/// partial-failure-tolerant batch (Business Rule 10).
/// </summary>
[Route("api/v1/rf-devices/scans")]
public sealed class RfScanCommandsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = RfDevicePermissions.RfDeviceScanRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RfScanCommandDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? deviceId, [FromQuery] RfScanCommandStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchScanCommandsQuery(currentUser.RequireCompanyId(), parameters, deviceId, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceScanRead)]
    [ProducesResponseType(typeof(ApiResponse<RfScanCommandDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetScanCommandByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = RfDevicePermissions.RfDeviceScanSubmit)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit(SubmitScanCommandRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new SubmitScanCommandCommand(
                request.DeviceId, request.SessionId, request.ClientScanId, request.RawValue, request.Symbology, request.TargetEntityType,
                request.TargetEntityId),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("sync")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceScanSync)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<SyncScanResultDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Sync(SyncScanCommandsRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SyncScanCommandsCommand(request.DeviceId, request.SessionId, request.Items), cancellationToken);
        return Success(result);
    }
}
