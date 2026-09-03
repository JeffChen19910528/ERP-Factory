using Microsoft.EntityFrameworkCore;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;
using CycleCountPlanEntity = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - CycleCountTasks are only ever added
/// at Create, before the aggregate's first save (never added post-load; RecordCount/RequestRecount only
/// mutate fields on already-tracked rows), matching PurchaseReturnRepository's own simpler baseline case.</summary>
public sealed class CycleCountPlanRepository(InventoryDbContext dbContext) : EfRepository<CycleCountPlanEntity, Guid>(dbContext), ICycleCountPlanRepository
{
    public async override Task<CycleCountPlanEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.CycleCountPlans.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<CycleCountPlanEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.CycleCountPlans.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
