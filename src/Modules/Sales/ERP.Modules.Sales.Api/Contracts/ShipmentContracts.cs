using ERP.Modules.Sales.Application.Shipments.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateShipmentRequest(
    string Code, Guid SalesOrderId, Guid WarehouseId, string? Remark, IReadOnlyCollection<ShipmentLineInput> Lines);

public sealed record ShipOrderRequest(
    string CarrierName, string? CarrierService, string TrackingNumber, decimal? ShippingCost,
    DateOnly ShipDate, DateOnly? EstimatedDeliveryDate);

public sealed record CancelShipmentRequest(string? Reason);

public sealed record ConfirmDeliveryRequest(DateOnly ActualDeliveryDate, string? DeliveryNote);
