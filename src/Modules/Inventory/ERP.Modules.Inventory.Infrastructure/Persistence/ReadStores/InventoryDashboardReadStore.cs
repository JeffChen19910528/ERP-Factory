using ERP.Modules.Inventory.Application.Stock.Queries.GetInventoryDashboard;
using Microsoft.EntityFrameworkCore;
using InventoryReservationStatus = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservationStatus;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class InventoryDashboardReadStore(InventoryDbContext dbContext) : IInventoryDashboardReadStore
{
    private static readonly InventoryReservationStatus[] ActiveStatuses =
    [
        InventoryReservationStatus.Requested, InventoryReservationStatus.PartiallyReserved, InventoryReservationStatus.Reserved
    ];

    public async Task<InventoryDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var stockItems = dbContext.StockItems.AsNoTracking().Where(s => s.CompanyId == companyId);

        var totalOnHand = await stockItems.SumAsync(s => s.OnHandQuantity, cancellationToken);
        var totalReserved = await stockItems.SumAsync(s => s.ReservedQuantity, cancellationToken);
        var totalAvailable = totalOnHand - totalReserved;

        var reservations = dbContext.Reservations.AsNoTracking().Where(r => r.CompanyId == companyId);

        var activeCount = await reservations.CountAsync(r => ActiveStatuses.Contains(r.Status), cancellationToken);
        var partiallyReservedCount = await reservations.CountAsync(r => r.Status == InventoryReservationStatus.PartiallyReserved, cancellationToken);
        var expiredCount = await reservations.CountAsync(r => r.Status == InventoryReservationStatus.Expired, cancellationToken);

        var utilization = totalOnHand > 0 ? (double)(totalReserved / totalOnHand) * 100 : 0;

        var warehouseStats = await reservations
            .Where(r => ActiveStatuses.Contains(r.Status))
            .GroupBy(r => r.WarehouseId)
            .Select(g => new { WarehouseId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var warehouseReservedQuantities = await stockItems
            .GroupBy(s => s.WarehouseId)
            .Select(g => new { WarehouseId = g.Key, Reserved = g.Sum(s => s.ReservedQuantity) })
            .ToListAsync(cancellationToken);

        var warehouseStatistics = warehouseStats
            .Select(w => new WarehouseReservationStatDto(
                w.WarehouseId, w.Count, warehouseReservedQuantities.FirstOrDefault(r => r.WarehouseId == w.WarehouseId)?.Reserved ?? 0m))
            .ToArray();

        return new InventoryDashboardDto(
            totalOnHand, totalReserved, totalAvailable, activeCount, partiallyReservedCount, expiredCount, utilization, warehouseStatistics);
    }
}
