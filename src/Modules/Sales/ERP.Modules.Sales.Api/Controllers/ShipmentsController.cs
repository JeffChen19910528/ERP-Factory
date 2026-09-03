using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Api.Contracts;
using ERP.Modules.Sales.Application.Shipments.Commands.CancelShipment;
using ERP.Modules.Sales.Application.Shipments.Commands.ConfirmDelivery;
using ERP.Modules.Sales.Application.Shipments.Commands.ConfirmPacking;
using ERP.Modules.Sales.Application.Shipments.Commands.ConfirmPicking;
using ERP.Modules.Sales.Application.Shipments.Commands.CreateShipment;
using ERP.Modules.Sales.Application.Shipments.Commands.GeneratePickList;
using ERP.Modules.Sales.Application.Shipments.Commands.ShipOrder;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDashboard;
using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDetail;
using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentHistory;
using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentStatus;
using ERP.Modules.Sales.Application.Shipments.Queries.SearchShipments;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Sales.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Sales.Api.Controllers;

/// <summary>
/// Full REST surface for the physical fulfilment of an Approved and Reserved Sales Order - Picking,
/// Packing, carrier/tracking assignment, and Delivery Confirmation. Distinct from
/// ShipmentRequestsController (which only records that a shipment was asked for). Permission policies
/// use the `Sales.Shipment.*` prefix, matching the dominant `Sales.Order.*`/`Sales.Inventory.*`
/// convention rather than the older bare `Shipment.*` prefix already on ShipmentRequestsController.
/// </summary>
[Route("api/v1/sales/shipments")]
public sealed class ShipmentsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = SalesPermissions.SalesShipmentRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ShipmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] PagedQueryParameters parameters, [FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SearchShipmentsQuery(currentUser.RequireCompanyId(), parameters, status), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRead)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetShipmentDetailQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/status")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRead)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetShipmentStatusQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<ShipmentHistoryEntryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetShipmentHistoryQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = SalesPermissions.SalesShipmentRead)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentDashboardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetShipmentDashboardQuery(currentUser.RequireCompanyId()), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = SalesPermissions.SalesShipmentCreate)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateShipmentRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateShipmentCommand(request.Code, request.SalesOrderId, request.WarehouseId, request.Remark, request.Lines), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    [HttpPost("{id:guid}/pick-list")]
    [Authorize(Policy = SalesPermissions.SalesShipmentUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GeneratePickList(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new GeneratePickListCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/confirm-picking")]
    [Authorize(Policy = SalesPermissions.SalesShipmentConfirm)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmPicking(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmPickingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/confirm-packing")]
    [Authorize(Policy = SalesPermissions.SalesShipmentConfirm)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmPacking(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmPackingCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/ship")]
    [Authorize(Policy = SalesPermissions.SalesShipmentConfirm)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Ship(Guid id, ShipOrderRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ShipOrderCommand(
            id, request.CarrierName, request.CarrierService, request.TrackingNumber, request.ShippingCost,
            request.ShipDate, request.EstimatedDeliveryDate), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/confirm-delivery")]
    [Authorize(Policy = SalesPermissions.SalesShipmentDeliver)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmDelivery(Guid id, ConfirmDeliveryRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ConfirmDeliveryCommand(id, request.ActualDeliveryDate, request.DeliveryNote), cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Policy = SalesPermissions.SalesShipmentCancel)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancelShipmentRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelShipmentCommand(id, request.Reason), cancellationToken);
        return NoContent();
    }
}
