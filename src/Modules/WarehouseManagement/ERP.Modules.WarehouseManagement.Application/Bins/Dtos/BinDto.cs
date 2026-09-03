namespace ERP.Modules.WarehouseManagement.Application.Bins.Dtos;

public sealed record BinDto(
    Guid Id,
    Guid WarehouseId,
    string Code,
    string ZoneCode,
    string AisleCode,
    string RackCode,
    string ShelfCode,
    string BinType,
    string Status,
    decimal? CapacityMaxQuantity,
    string? CapacityUnitOfMeasure,
    string? Remark,
    bool IsAvailable);

public sealed record BinAvailabilityDto(Guid BinId, string Status, bool IsAvailable);
