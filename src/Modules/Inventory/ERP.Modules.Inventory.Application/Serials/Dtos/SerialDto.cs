namespace ERP.Modules.Inventory.Application.Serials.Dtos;

public sealed record SerialDto(
    Guid Id,
    Guid ProductId,
    string SerialNumber,
    Guid? LotId,
    Guid? BatchId,
    string Status,
    string? Remark);

public sealed record SerialAvailabilityDto(Guid ProductId, string SerialNumber, bool IsOnHand, decimal NetQuantity, bool IsReserved);

public sealed record SerialReservationDto(
    Guid InventoryReservationId,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    bool IsReleased);
