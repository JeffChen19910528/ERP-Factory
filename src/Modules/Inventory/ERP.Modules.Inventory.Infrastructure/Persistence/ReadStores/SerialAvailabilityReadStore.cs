using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialAvailability;
using Microsoft.EntityFrameworkCore;
using InventoryTransactionDirection = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransactionDirection;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Derives Serial Availability from InventoryTransaction history (no per-serial StockItem row
/// exists) - materializes Company+Product-scoped transactions server-side, then filters by exact
/// SerialNumbers membership client-side (never a SQL LIKE/substring match - see
/// docs/specifications/usecases/inventory/SerialNumberManagement.md's Constraints). Cross-references
/// ReservationAllocation.SerialNumbers (same materialize-then-filter shape) for reservation status.</summary>
public sealed class SerialAvailabilityReadStore(InventoryDbContext dbContext) : ISerialAvailabilityReadStore
{
    public async Task<SerialAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default)
    {
        var transactions = await dbContext.InventoryTransactions.AsNoTracking()
            .Where(t => t.CompanyId == companyId && t.ProductId == productId)
            .ToListAsync(cancellationToken);

        var matching = transactions.Where(t => t.SerialNumbers.Contains(serialNumber)).ToList();

        var netQuantity = matching.Sum(t => t.Direction == InventoryTransactionDirection.In ? t.Quantity : -t.Quantity);

        var reservations = await dbContext.Reservations.AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.Allocations.Any(a => a.ProductId == productId))
            .ToListAsync(cancellationToken);

        var isReserved = reservations
            .SelectMany(r => r.Allocations)
            .Any(a => !a.IsReleased && a.ProductId == productId && a.SerialNumbers.Contains(serialNumber));

        return new SerialAvailabilityDto(productId, serialNumber, netQuantity > 0, netQuantity, isReserved);
    }
}
