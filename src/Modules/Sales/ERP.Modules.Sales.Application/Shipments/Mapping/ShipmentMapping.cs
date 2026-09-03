using ERP.Modules.Sales.Application.Shipments.Dtos;
using ShipmentEntity = global::ERP.Modules.Sales.Domain.Shipments.Shipment;

namespace ERP.Modules.Sales.Application.Shipments.Mapping;

public static class ShipmentMapping
{
    public static ShipmentDto ToDto(this ShipmentEntity shipment) => new(
        shipment.Id,
        shipment.Code,
        shipment.SalesOrderId,
        shipment.WarehouseId,
        shipment.Status.ToString(),
        shipment.CarrierName,
        shipment.CarrierService,
        shipment.TrackingNumber,
        shipment.ShippingCost,
        shipment.ShipDate,
        shipment.EstimatedDeliveryDate,
        shipment.ActualDeliveryDate,
        shipment.DeliveryNote,
        shipment.Remark,
        shipment.Lines.Select(l => new ShipmentLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity)).ToArray(),
        shipment.History.OrderBy(h => h.OccurredAt).Select(h => new ShipmentHistoryEntryDto(
            h.Id, h.Action.ToString(), h.OperatorId, h.WarehouseId, h.CarrierName, h.TrackingNumber, h.Status.ToString(), h.Reason, h.OccurredAt)).ToArray());

    public static ShipmentStatusDto ToStatusDto(this ShipmentEntity shipment) => new(
        shipment.Id, shipment.Code, shipment.SalesOrderId, shipment.Status.ToString(), shipment.TrackingNumber);
}
