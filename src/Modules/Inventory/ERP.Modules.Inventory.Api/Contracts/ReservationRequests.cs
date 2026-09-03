using ERP.Modules.Inventory.Application.Reservations.Dtos;

namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record ReserveInventoryRequest(
    string SourceModule, string SourceEntityId, Guid WarehouseId, int Priority, DateTimeOffset? ExpiresAt,
    IReadOnlyCollection<ReservationLineInput> Lines);

public sealed record ReleaseReservationRequest(string? Reason);

public sealed record CancelReservationRequest(string? Reason);

public sealed record RollbackAllocationRequest(Guid AllocationId, string Reason);
