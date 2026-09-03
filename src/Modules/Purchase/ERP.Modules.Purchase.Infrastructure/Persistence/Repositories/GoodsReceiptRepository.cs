using Microsoft.EntityFrameworkCore;
using GoodsReceiptEntity = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - GoodsReceiptLines are only ever
/// added at Create, before the aggregate's first save, matching PurchaseOrderRepository's own simpler
/// baseline case.</summary>
public sealed class GoodsReceiptRepository(PurchaseDbContext dbContext) : EfRepository<GoodsReceiptEntity, Guid>(dbContext), IGoodsReceiptRepository
{
    public async override Task<GoodsReceiptEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.GoodsReceipts.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<GoodsReceiptEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.GoodsReceipts.Include(r => r.Lines).FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
