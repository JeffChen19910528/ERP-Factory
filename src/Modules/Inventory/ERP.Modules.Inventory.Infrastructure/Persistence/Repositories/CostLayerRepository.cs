using Microsoft.EntityFrameworkCore;
using ICostLayerRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostLayerRepository;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class CostLayerRepository(InventoryDbContext dbContext) : EfRepository<CostLayerAggregate, Guid>(dbContext), ICostLayerRepository
{
    public async Task<IReadOnlyList<CostLayerAggregate>> GetByProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        // Ordered client-side - CreatedAt is a DateTimeOffset, which the SQLite provider used by this
        // module's own test suite cannot translate in ORDER BY (see InventoryTransactionRepository's own
        // identical note).
        var layers = await dbContext.CostLayers
            .Where(l => l.CompanyId == companyId && l.ProductId == productId && l.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

        return layers.OrderBy(l => l.ReceivedDate).ThenBy(l => l.CreatedAt).ThenBy(l => l.Id).ToList();
    }

    public async Task RemoveAllForProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        var layers = await dbContext.CostLayers
            .Where(l => l.CompanyId == companyId && l.ProductId == productId && l.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

        dbContext.CostLayers.RemoveRange(layers);
    }

}
