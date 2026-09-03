using Microsoft.EntityFrameworkCore;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class InventoryReservationRepository(InventoryDbContext dbContext) : EfRepository<InventoryReservationEntity, Guid>(dbContext), IInventoryReservationRepository
{
    public async Task<InventoryReservationEntity?> GetBySourceAsync(string sourceModule, string sourceEntityId, CancellationToken cancellationToken = default) =>
        await dbContext.Reservations.FirstOrDefaultAsync(r => r.SourceModule == sourceModule && r.SourceEntityId == sourceEntityId, cancellationToken);

}
