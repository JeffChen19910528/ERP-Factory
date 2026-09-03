namespace ERP.Modules.Inventory.Application.Batches.Dtos;

public sealed record BatchDto(
    Guid Id,
    Guid ProductId,
    string BatchNumber,
    Guid? LotId,
    DateOnly? ManufacturingDate,
    DateOnly? ExpirationDate,
    string? SupplierBatchNumber,
    string Status,
    string? Remark);

public sealed record BatchWarehouseAvailabilityDto(Guid WarehouseId, decimal OnHandQuantity, decimal ReservedQuantity, decimal AvailableQuantity);

public sealed record BatchAvailabilityDto(
    Guid ProductId,
    string BatchNumber,
    decimal TotalOnHandQuantity,
    decimal TotalReservedQuantity,
    decimal TotalAvailableQuantity,
    IReadOnlyCollection<BatchWarehouseAvailabilityDto> ByWarehouse);

public sealed record BatchReservationDto(
    Guid InventoryReservationId,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    decimal Quantity,
    decimal FulfilledQuantity,
    decimal RemainingToFulfill,
    bool IsReleased);
