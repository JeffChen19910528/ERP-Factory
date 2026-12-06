using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotAvailability;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads StockItem directly (same module) - StockItem remains the sole source of truth for
/// quantity, never duplicated onto Lot itself.</summary>
public sealed class LotAvailabilityReadStore(InventoryDbContext dbContext) : ILotAvailabilityReadStore
{
    public async Task<LotAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default)
    {
        var stockItems = await dbContext.StockItems.AsNoTracking()
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.LotNumber == lotNumber)
            .ToListAsync(cancellationToken);

        var byWarehouse = stockItems
            .Select(s => new LotWarehouseAvailabilityDto(s.WarehouseId, s.OnHandQuantity, s.ReservedQuantity, s.AvailableQuantity))
            .ToList();

        return new LotAvailabilityDto(
            productId,
            lotNumber,
            byWarehouse.Sum(w => w.OnHandQuantity),
            byWarehouse.Sum(w => w.ReservedQuantity),
            byWarehouse.Sum(w => w.AvailableQuantity),
            byWarehouse);
    }
}
