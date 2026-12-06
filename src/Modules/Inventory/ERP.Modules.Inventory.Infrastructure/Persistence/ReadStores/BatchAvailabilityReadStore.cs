using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchAvailability;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads StockItem directly (same module) - StockItem remains the sole source of truth for
/// quantity, never duplicated onto Batch itself. Mirrors LotAvailabilityReadStore exactly, filtered by
/// BatchNumber instead of LotNumber.</summary>
public sealed class BatchAvailabilityReadStore(InventoryDbContext dbContext) : IBatchAvailabilityReadStore
{
    public async Task<BatchAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default)
    {
        var stockItems = await dbContext.StockItems.AsNoTracking()
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.BatchNumber == batchNumber)
            .ToListAsync(cancellationToken);

        var byWarehouse = stockItems
            .Select(s => new BatchWarehouseAvailabilityDto(s.WarehouseId, s.OnHandQuantity, s.ReservedQuantity, s.AvailableQuantity))
            .ToList();

        return new BatchAvailabilityDto(
            productId,
            batchNumber,
            byWarehouse.Sum(w => w.OnHandQuantity),
            byWarehouse.Sum(w => w.ReservedQuantity),
            byWarehouse.Sum(w => w.AvailableQuantity),
            byWarehouse);
    }
}
