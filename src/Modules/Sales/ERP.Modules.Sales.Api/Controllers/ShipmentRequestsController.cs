using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.ShipmentRequests.Commands.CancelShipmentRequest;
using ERP.Modules.Sales.Application.ShipmentRequests.Commands.ConfirmShipmentRequest;
using ERP.Modules.Sales.Application.ShipmentRequests.Commands.CreateShipmentRequest;
using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using ERP.Modules.Sales.Application.ShipmentRequests.Queries.GetShipmentRequestById;
using ERP.Modules.Sales.Application.ShipmentRequests.Queries.SearchShipmentRequests;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

[Route("api/v1/sales/shipment-requests")]
public sealed class ShipmentRequestsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesShipmentRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ShipmentRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchShipmentRequestsQuery(currentUser.RequireCompanyId(), parameters), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRequestRead)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentRequestDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetShipmentRequestByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesShipmentRequestCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateShipmentRequestRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateShipmentRequestCommand(
            request.Code, request.SalesOrderId, request.WarehouseId, request.RequestedShipDate, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPatch("{id:guid}/confirm")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRequestUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmShipmentRequestCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRequestUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelShipmentRequestCommand(id), cancellationToken);
        return NoContent();
    }
}
