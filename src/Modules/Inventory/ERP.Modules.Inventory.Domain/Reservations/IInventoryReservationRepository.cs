using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Reservations;

public interface IInventoryReservationRepository : IRepository<InventoryReservation, Guid>
{
    Task<InventoryReservation?> GetBySourceAsync(string sourceModule, string sourceEntityId, CancellationToken cancellationToken = default);
}
