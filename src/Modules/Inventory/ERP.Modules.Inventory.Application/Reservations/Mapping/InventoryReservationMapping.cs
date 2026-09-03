using ERP.Modules.Inventory.Application.Reservations.Dtos;
using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.Application.Reservations.Mapping;

public static class InventoryReservationMapping
{
    public static InventoryReservationDto ToDto(this InventoryReservationEntity reservation) => new(
        reservation.Id,
        reservation.SourceModule,
        reservation.SourceEntityId,
        reservation.WarehouseId,
        reservation.Priority,
        reservation.ExpiresAt,
        reservation.Status.ToString(),
        reservation.RequestLines.Select(l => new ReservationRequestLineDto(
            l.Id, l.LineNumber, l.ProductId, l.RequestedQuantity, l.RequestedWarehouseId, l.AllocatedQuantity, l.RemainingQuantity)).ToArray(),
        reservation.Allocations.Select(a => new ReservationAllocationDto(
            a.Id, a.LineNumber, a.ProductId, a.WarehouseId, a.StockItemId, a.LotNumber, a.BatchNumber, a.Quantity, a.IsReleased, a.SerialNumbers)).ToArray(),
        reservation.History.OrderBy(h => h.OccurredAt).Select(h => new ReservationHistoryEntryDto(
            h.Id, h.Action.ToString(), h.OperatorId, h.WarehouseId, h.LotNumber, h.SerialNumber, h.Quantity, h.Reason, h.OccurredAt)).ToArray());

    public static ReservationStatusDto ToStatusDto(this InventoryReservationEntity reservation) => new(
        reservation.Id, reservation.SourceModule, reservation.SourceEntityId, reservation.Status.ToString(), reservation.Priority, reservation.ExpiresAt);
}
