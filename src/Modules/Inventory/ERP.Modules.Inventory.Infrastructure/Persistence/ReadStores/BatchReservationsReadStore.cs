using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchReservations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryReservation's own Allocations directly (same module) - a read-only view of
/// which reservations currently hold this Batch's own (ProductId, BatchNumber). Mirrors
/// LotReservationsReadStore exactly, including its own fix for SQLite's lack of SQL APPLY support -
/// matching aggregates are materialized server-side, then flattened client-side.</summary>
public sealed class BatchReservationsReadStore(InventoryDbContext dbContext) : IBatchReservationsReadStore
{
    public async Task<IReadOnlyCollection<BatchReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default)
    {
        var reservations = await dbContext.Reservations.AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.Allocations.Any(a => a.ProductId == productId && a.BatchNumber == batchNumber))
            .ToListAsync(cancellationToken);

        return reservations
            .SelectMany(r => r.Allocations
                .Where(a => a.ProductId == productId && a.BatchNumber == batchNumber)
                .Select(a => new BatchReservationDto(r.Id, r.SourceModule, r.SourceEntityId, a.WarehouseId, a.Quantity, a.FulfilledQuantity, a.RemainingToFulfill, a.IsReleased)))
            .ToList();
    }
}
