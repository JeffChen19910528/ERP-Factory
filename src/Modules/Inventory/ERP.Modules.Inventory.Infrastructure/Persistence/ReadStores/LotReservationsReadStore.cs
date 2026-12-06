using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotReservations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryReservation's own Allocations directly (same module) - a read-only view of
/// which reservations currently hold this Lot's own (ProductId, LotNumber). Introduces no new
/// reservation-writing capability.</summary>
public sealed class LotReservationsReadStore(InventoryDbContext dbContext) : ILotReservationsReadStore
{
    public async Task<IReadOnlyCollection<LotReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default)
    {
        // Materialized then flattened client-side rather than a server-side SelectMany over the owned
        // Allocations collection with a parent-property projection - the latter requires the SQL APPLY
        // operator, which SQLite (this test suite's provider) does not support; SQL Server would support
        // it, but this shape works identically on both without relying on provider-specific capability.
        var reservations = await dbContext.Reservations.AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.Allocations.Any(a => a.ProductId == productId && a.LotNumber == lotNumber))
            .ToListAsync(cancellationToken);

        return reservations
            .SelectMany(r => r.Allocations
                .Where(a => a.ProductId == productId && a.LotNumber == lotNumber)
                .Select(a => new LotReservationDto(r.Id, r.SourceModule, r.SourceEntityId, a.WarehouseId, a.Quantity, a.FulfilledQuantity, a.RemainingToFulfill, a.IsReleased)))
            .ToList();
    }
}
