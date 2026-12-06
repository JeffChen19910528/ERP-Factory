using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialReservations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryReservation's own Allocations directly (same module) - materializes matching
/// aggregates server-side, then flattens/filters by exact SerialNumbers membership client-side (mirrors
/// LotReservationsReadStore/BatchReservationsReadStore's own fix for SQLite's lack of SQL APPLY
/// support).</summary>
public sealed class SerialReservationsReadStore(InventoryDbContext dbContext) : ISerialReservationsReadStore
{
    public async Task<IReadOnlyCollection<SerialReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default)
    {
        var reservations = await dbContext.Reservations.AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.Allocations.Any(a => a.ProductId == productId))
            .ToListAsync(cancellationToken);

        return reservations
            .SelectMany(r => r.Allocations
                .Where(a => a.ProductId == productId && a.SerialNumbers.Contains(serialNumber))
                .Select(a => new SerialReservationDto(r.Id, r.SourceModule, r.SourceEntityId, a.WarehouseId, a.IsReleased)))
            .ToList();
    }
}
