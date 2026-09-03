using Microsoft.EntityFrameworkCore;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - StockAdjustmentLines are only ever
/// added at Create, before the aggregate's first save (never added post-load), matching
/// CycleCountPlanRepository/PurchaseReturnRepository's own simpler baseline case.</summary>
public sealed class StockAdjustmentRepository(InventoryDbContext dbContext) : EfRepository<StockAdjustmentAggregate, Guid>(dbContext), IStockAdjustmentRepository
{
    public async override Task<StockAdjustmentAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.StockAdjustments.Include(a => a.Lines).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<StockAdjustmentAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.StockAdjustments.Include(a => a.Lines).FirstOrDefaultAsync(a => a.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
