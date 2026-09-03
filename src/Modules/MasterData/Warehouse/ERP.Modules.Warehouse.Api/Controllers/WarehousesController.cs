using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Warehouse.Api.Contracts;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.ActivateWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.AddWarehouseZone;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.ArchiveWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.CreateWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.DeactivateWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.SetDefaultWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Commands.UpdateWarehouse;
using ERP.Modules.Warehouse.Application.Warehouses.Dtos;
using ERP.Modules.Warehouse.Application.Warehouses.Queries.GetWarehouseById;
using ERP.Modules.Warehouse.Application.Warehouses.Queries.SearchWarehouses;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Warehouse.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Warehouse.Api.Controllers;

[Route("api/v1/master/warehouses")]
public sealed class WarehousesController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = WarehousePermissions.WarehouseRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<WarehouseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchWarehousesQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = WarehousePermissions.WarehouseRead)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetWarehouseByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = WarehousePermissions.WarehouseCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateWarehouseRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateWarehouseCommand(request.Code, request.Name, request.Type), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = WarehousePermissions.WarehouseUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(Guid id, UpdateWarehouseRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateWarehouseCommand(id, request.Name, request.Line1, request.City, request.PostalCode, request.CountryCode), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Policy = WarehousePermissions.WarehouseUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ActivateWarehouseCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = WarehousePermissions.WarehouseUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateWarehouseCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/archive")]
    [Authorize(Policy = WarehousePermissions.WarehouseDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveWarehouseCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/set-default")]
    [Authorize(Policy = WarehousePermissions.WarehouseUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetDefault(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new SetDefaultWarehouseCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/zones")]
    [Authorize(Policy = WarehousePermissions.WarehouseUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddZone(Guid id, AddWarehouseZoneRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddWarehouseZoneCommand(id, request.Code, request.Name), cancellationToken);
        return NoContent();
    }
}
