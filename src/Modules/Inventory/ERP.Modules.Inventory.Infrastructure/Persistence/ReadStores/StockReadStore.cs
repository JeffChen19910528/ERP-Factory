using ERP.Modules.Inventory.Application.Stock.Dtos;
using ERP.Modules.Inventory.Application.Stock.Queries.GetProductStock;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class StockReadStore(InventoryDbContext dbContext) : IStockReadStore
{
    public async Task<IReadOnlyCollection<StockItemDto>> GetForProductAsync(
        Guid companyId, Guid productId, Guid? warehouseId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.StockItems.AsNoTracking().Where(s => s.CompanyId == companyId && s.ProductId == productId);

        if (warehouseId is { } id)
        {
            query = query.Where(s => s.WarehouseId == id);
        }

        var items = await query.OrderBy(s => s.ReceivedDate).ToListAsync(cancellationToken);

        return items.Select(s => new StockItemDto(
            s.Id, s.ProductId, s.WarehouseId, s.LotNumber, s.BatchNumber, s.ExpirationDate, s.ReceivedDate,
            s.OnHandQuantity, s.ReservedQuantity, s.AvailableQuantity)).ToArray();
    }
}
