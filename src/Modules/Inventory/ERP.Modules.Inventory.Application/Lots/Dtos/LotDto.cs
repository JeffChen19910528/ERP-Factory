namespace ERP.Modules.Inventory.Application.Lots.Dtos;

public sealed record LotDto(
    Guid Id,
    Guid ProductId,
    string LotNumber,
    DateOnly? ManufacturingDate,
    DateOnly? ExpirationDate,
    string? SupplierLotNumber,
    string Status,
    string? Remark);

public sealed record LotWarehouseAvailabilityDto(Guid WarehouseId, decimal OnHandQuantity, decimal ReservedQuantity, decimal AvailableQuantity);

public sealed record LotAvailabilityDto(
    Guid ProductId,
    string LotNumber,
    decimal TotalOnHandQuantity,
    decimal TotalReservedQuantity,
    decimal TotalAvailableQuantity,
    IReadOnlyCollection<LotWarehouseAvailabilityDto> ByWarehouse);

public sealed record LotReservationDto(
    Guid InventoryReservationId,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    decimal Quantity,
    decimal FulfilledQuantity,
    decimal RemainingToFulfill,
    bool IsReleased);
