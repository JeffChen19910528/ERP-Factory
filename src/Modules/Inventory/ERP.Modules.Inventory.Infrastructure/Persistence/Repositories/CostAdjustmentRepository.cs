using Microsoft.EntityFrameworkCore;
using ICostAdjustmentRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostAdjustmentRepository;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class CostAdjustmentRepository(InventoryDbContext dbContext) : EfRepository<CostAdjustmentAggregate, Guid>(dbContext), ICostAdjustmentRepository
{
    public async Task<IReadOnlyList<CostAdjustmentAggregate>> SearchByProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        // Ordered client-side - AdjustedAt is a DateTimeOffset, which the SQLite provider used by this
        // module's own test suite cannot translate in ORDER BY (see InventoryTransactionRepository's own
        // identical note).
        var adjustments = await dbContext.CostAdjustments
            .Where(a => a.CompanyId == companyId && a.ProductId == productId && a.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

        return adjustments.OrderByDescending(a => a.AdjustedAt).ToList();
    }

}
