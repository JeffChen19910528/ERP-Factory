using Microsoft.EntityFrameworkCore;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;
using PurchaseReturnEntity = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - PurchaseReturnLines are only ever
/// added at Create, before the aggregate's first save, matching GoodsReceiptRepository's own simpler
/// baseline case.</summary>
public sealed class PurchaseReturnRepository(PurchaseDbContext dbContext) : EfRepository<PurchaseReturnEntity, Guid>(dbContext), IPurchaseReturnRepository
{
    public async override Task<PurchaseReturnEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PurchaseReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<PurchaseReturnEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.PurchaseReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
