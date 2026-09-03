namespace ERP.Modules.Inventory.Application.Reservations.Dtos;

public sealed record ReservationLineInput(Guid ProductId, decimal Quantity, Guid? WarehouseId);

public sealed record ReservationRequestLineDto(Guid Id, int LineNumber, Guid ProductId, decimal RequestedQuantity, Guid? RequestedWarehouseId, decimal AllocatedQuantity, decimal RemainingQuantity);

public sealed record ReservationAllocationDto(
    Guid Id, int LineNumber, Guid ProductId, Guid WarehouseId, Guid StockItemId, string? LotNumber, string? BatchNumber,
    decimal Quantity, bool IsReleased, IReadOnlyCollection<string> SerialNumbers);

public sealed record ReservationHistoryEntryDto(
    Guid Id, string Action, Guid OperatorId, Guid? WarehouseId, string? LotNumber, string? SerialNumber, decimal? Quantity, string? Reason, DateTimeOffset OccurredAt);

public sealed record InventoryReservationDto(
    Guid Id,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    int Priority,
    DateTimeOffset? ExpiresAt,
    string Status,
    IReadOnlyCollection<ReservationRequestLineDto> RequestLines,
    IReadOnlyCollection<ReservationAllocationDto> Allocations,
    IReadOnlyCollection<ReservationHistoryEntryDto> History);

/// <summary>Lightweight projection for GetReservationStatusQuery / list views - the full
/// InventoryReservationDto without lines/allocations/history.</summary>
public sealed record ReservationStatusDto(Guid Id, string SourceModule, string SourceEntityId, string Status, int Priority, DateTimeOffset? ExpiresAt);
