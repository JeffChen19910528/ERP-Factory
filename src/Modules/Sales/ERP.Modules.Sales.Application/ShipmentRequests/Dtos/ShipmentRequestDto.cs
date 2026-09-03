namespace ERP.Modules.Sales.Application.ShipmentRequests.Dtos;

public sealed record ShipmentRequestLineInput(Guid SalesOrderLineId, Guid ProductId, decimal Quantity);

public sealed record ShipmentRequestLineDto(Guid Id, Guid SalesOrderLineId, Guid ProductId, decimal Quantity);

public sealed record ShipmentRequestDto(
    Guid Id,
    string Code,
    Guid SalesOrderId,
    Guid WarehouseId,
    DateOnly RequestedShipDate,
    string? Remark,
    string Status,
    IReadOnlyCollection<ShipmentRequestLineDto> Lines);
