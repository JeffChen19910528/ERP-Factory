using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateShipmentRequestRequest(
    string Code, Guid SalesOrderId, Guid WarehouseId, DateOnly RequestedShipDate, string? Remark,
    IReadOnlyCollection<ShipmentRequestLineInput> Lines);
