using Microsoft.EntityFrameworkCore;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - StockTransferLines are only ever
/// added at Create, before the aggregate's first save (never added post-load), matching
/// StockAdjustmentRepository/CycleCountPlanRepository's own simpler baseline case.</summary>
public sealed class StockTransferRepository(InventoryDbContext dbContext) : EfRepository<StockTransferAggregate, Guid>(dbContext), IStockTransferRepository
{
    public async override Task<StockTransferAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.StockTransfers.Include(t => t.Lines).FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<StockTransferAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.StockTransfers.Include(t => t.Lines).FirstOrDefaultAsync(t => t.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
