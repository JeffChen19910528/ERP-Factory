using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using ShipmentRequestEntity = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Mapping;

public static class ShipmentRequestMapping
{
    public static ShipmentRequestDto ToDto(this ShipmentRequestEntity request) => new(
        request.Id,
        request.Code,
        request.SalesOrderId,
        request.WarehouseId,
        request.RequestedShipDate,
        request.Remark,
        request.Status.ToString(),
        request.Lines.Select(l => new ShipmentRequestLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity)).ToArray());
}
