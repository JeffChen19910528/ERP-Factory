using Microsoft.EntityFrameworkCore;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using StockItemEntity = global::ERP.Modules.Inventory.Domain.Stock.StockItem;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class StockItemRepository(InventoryDbContext dbContext) : EfRepository<StockItemEntity, Guid>(dbContext), IStockItemRepository
{
    public async Task<IReadOnlyList<StockItemEntity>> GetAvailableAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        await dbContext.StockItems
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId && s.OnHandQuantity > s.ReservedQuantity)
            .ToListAsync(cancellationToken);

    public Task<decimal> GetAvailableQuantityAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        dbContext.StockItems
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId)
            .SumAsync(s => s.OnHandQuantity - s.ReservedQuantity, cancellationToken);

    public Task<decimal> GetOnHandQuantityAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        dbContext.StockItems
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId)
            .SumAsync(s => s.OnHandQuantity, cancellationToken);

    public Task<StockItemEntity?> GetByLotAsync(Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, CancellationToken cancellationToken = default) =>
        dbContext.StockItems.FirstOrDefaultAsync(
            s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId && s.LotNumber == lotNumber,
            cancellationToken);

    public async Task<IReadOnlyList<StockItemEntity>> GetAllLotsAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        await dbContext.StockItems
            .Where(s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

}
