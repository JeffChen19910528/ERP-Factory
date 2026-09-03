using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Api.Contracts;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.ActivateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.BlockBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.CreateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.DeactivateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.DeleteBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.MarkBinFull;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.SetBinUnderMaintenance;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.UpdateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinAvailability;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinById;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BinStatus = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinStatus;
using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;
using ERP.Modules.WarehouseManagement.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.WarehouseManagement.Api.Controllers;

/// <summary>
/// Bin CRUD is direct, permission-gated Warehouse Supervisor action - no Workflow approval (Business Rule
/// 8, docs/specifications/usecases/warehouse/BinLocationManagement.md). Status transitions are explicit
/// endpoints, never a raw PUT of the Status field.
/// </summary>
[Route("api/v1/warehouse-management/bins")]
public sealed class BinsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BinDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] PagedQueryParameters parameters, [FromQuery] Guid? warehouseId, [FromQuery] string? zoneCode,
        [FromQuery] string? aisleCode, [FromQuery] string? rackCode, [FromQuery] string? shelfCode,
        [FromQuery] BinType? binType, [FromQuery] BinStatus? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SearchBinsQuery(currentUser.RequireCompanyId(), parameters, warehouseId, zoneCode, aisleCode, rackCode, shelfCode, binType, status),
            cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinRead)]
    [ProducesResponseType(typeof(ApiResponse<BinDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBinByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/availability")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinRead)]
    [ProducesResponseType(typeof(ApiResponse<BinAvailabilityDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailability(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBinAvailabilityQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateBinRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new CreateBinCommand(
                request.WarehouseId, request.Code, request.ZoneCode, request.AisleCode, request.RackCode, request.ShelfCode,
                request.BinType, request.CapacityMaxQuantity, request.CapacityUnitOfMeasure, request.Remark),
            cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateBinRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(
            new UpdateBinCommand(id, request.BinType, request.CapacityMaxQuantity, request.CapacityUnitOfMeasure, request.Remark),
            cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateBinCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/block")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Block(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new BlockBinCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/maintenance")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetUnderMaintenance(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SetBinUnderMaintenanceCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/mark-full")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkFull(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkBinFullCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinChangeStatus)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateBinCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = WarehouseManagementPermissions.WarehouseManagementBinDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteBinCommand(id), cancellationToken);
        return NoContent();
    }
}
