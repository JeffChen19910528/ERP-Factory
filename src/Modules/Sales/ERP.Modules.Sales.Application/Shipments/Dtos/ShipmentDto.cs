namespace ERP.Modules.Sales.Application.Shipments.Dtos;

public sealed record ShipmentLineInput(Guid SalesOrderLineId, Guid ProductId, decimal Quantity);

public sealed record ShipmentLineDto(Guid Id, Guid SalesOrderLineId, Guid ProductId, decimal Quantity);

public sealed record ShipmentHistoryEntryDto(
    Guid Id, string Action, Guid OperatorId, Guid WarehouseId, string? CarrierName, string? TrackingNumber,
    string Status, string? Reason, DateTimeOffset OccurredAt);

public sealed record ShipmentDto(
    Guid Id,
    string Code,
    Guid SalesOrderId,
    Guid WarehouseId,
    string Status,
    string? CarrierName,
    string? CarrierService,
    string? TrackingNumber,
    decimal? ShippingCost,
    DateOnly? ShipDate,
    DateOnly? EstimatedDeliveryDate,
    DateOnly? ActualDeliveryDate,
    string? DeliveryNote,
    string? Remark,
    IReadOnlyCollection<ShipmentLineDto> Lines,
    IReadOnlyCollection<ShipmentHistoryEntryDto> History);

/// <summary>Lightweight projection for GetShipmentStatusQuery/list views - the full ShipmentDto without
/// lines/history.</summary>
public sealed record ShipmentStatusDto(Guid Id, string Code, Guid SalesOrderId, string Status, string? TrackingNumber);
