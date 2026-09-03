using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.Application.Reservations.Services;

/// <summary>Shared allocation loop used by both ReserveInventoryCommandHandler (direct/manual
/// reservation) and InventoryReservationRequestedHandler (event-driven, from Sales) so the two paths
/// cannot drift on what "allocating a reservation" means - same pattern as Sales'
/// SalesOrderLineResolver being shared between Create and Edit.</summary>
public interface IReservationAllocationService
{
    Task AllocateAsync(InventoryReservationEntity reservation, Guid actorId, CancellationToken cancellationToken = default);
}
