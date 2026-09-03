using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Api.Contracts;
using ERP.Modules.RfDevice.Application.Devices.Commands.ActivateDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.AssignDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.DeactivateDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.RegisterDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.RetireDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.UnassignDevice;
using ERP.Modules.RfDevice.Application.Devices.Commands.UpdateDevice;
using ERP.Modules.RfDevice.Application.Devices.Dtos;
using ERP.Modules.RfDevice.Application.Devices.Queries.GetDeviceById;
using ERP.Modules.RfDevice.Application.Devices.Queries.SearchDevices;
using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Application.Sessions.Queries.GetDeviceOnlineStatus;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RfDeviceStatus = global::ERP.Modules.RfDevice.Domain.Devices.RfDeviceStatus;
using RfDeviceType = global::ERP.Modules.RfDevice.Domain.Devices.RfDeviceType;
using ERP.Modules.RfDevice.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.RfDevice.Api.Controllers;

/// <summary>
/// Device management is direct, permission-gated Administrator action - no Workflow approval (Business
/// Rule 9, docs/specifications/usecases/core/RfDeviceFoundation.md). No Delete - Retire is the terminal
/// Status.
/// </summary>
[Route("api/v1/rf-devices")]
public sealed class RfDevicesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<RfDeviceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] RfDeviceType? deviceType, [FromQuery] RfDeviceStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchDevicesQuery(currentUser.RequireCompanyId(), parameters, deviceType, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceRead)]
    [ProducesResponseType(typeof(ApiResponse<RfDeviceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDeviceByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/online-status")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceSessionRead)]
    [ProducesResponseType(typeof(ApiResponse<DeviceOnlineStatusDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOnlineStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDeviceOnlineStatusQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceRegister)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterDeviceRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new RegisterDeviceCommand(request.DeviceCode, request.DeviceType, request.SerialNumber, request.Remark), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateDeviceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateDeviceCommand(id, request.SerialNumber, request.Remark), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateDeviceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateDeviceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/retire")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Retire(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RetireDeviceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceAssign)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Assign(Guid id, AssignDeviceRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AssignDeviceCommand(id, request.UserId, request.WarehouseId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/unassign")]
    [Authorize(Policy = RfDevicePermissions.RfDeviceDeviceUnassign)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unassign(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnassignDeviceCommand(id), cancellationToken);
        return NoContent();
    }
}
