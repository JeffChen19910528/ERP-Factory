using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Api.Contracts;
using ERP.Modules.RfDevice.Application.Sessions.Commands.LoginDevice;
using ERP.Modules.RfDevice.Application.Sessions.Commands.LogoutDevice;
using ERP.Modules.RfDevice.Application.Sessions.Commands.RecordHeartbeat;
using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Application.Sessions.Queries.SearchDeviceSessions;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RfDeviceSessionStatus = global::ERP.Modules.RfDevice.Domain.Sessions.RfDeviceSessionStatus;
using ERP.Modules.RfDevice.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.RfDevice.Api.Controllers;

/// <summary>Login always ends any prior Active Session for the same Device first (Business Rule 2,
/// docs/specifications/usecases/core/RfDeviceFoundation.md).</summary>
[Route("api/v1/rf-devices/sessions")]
public sealed class RfDeviceSessionsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = RfDevicePermissions.RfDeviceSessionRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RfDeviceSessionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? deviceId, [FromQuery] RfDeviceSessionStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchDeviceSessionsQuery(currentUser.RequireCompanyId(), parameters, deviceId, status), cancellationToken);
        return Success(result);
    }

    [HttpPost("login")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceSessionLogin)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Login(LoginDeviceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new LoginDeviceCommand(request.DeviceId, request.UserId), cancellationToken);
        return Success(id);
    }

    [HttpPost("{id:guid}/logout")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceSessionLogout)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutDeviceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/heartbeat")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceSessionHeartbeat)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Heartbeat(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RecordHeartbeatCommand(id), cancellationToken);
        return NoContent();
    }
}
