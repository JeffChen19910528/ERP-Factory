using Microsoft.EntityFrameworkCore;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using PurchaseOrderEntity = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - PurchaseOrderLines are only ever
/// added at Create or Revision-replay, before the aggregate's first save, matching
/// SupplierQuotationRepository's own simpler baseline case (unlike Rfq's own Suppliers collection).</summary>
public sealed class PurchaseOrderRepository(PurchaseDbContext dbContext) : EfRepository<PurchaseOrderEntity, Guid>(dbContext), IPurchaseOrderRepository
{
    public async override Task<PurchaseOrderEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PurchaseOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<PurchaseOrderEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.PurchaseOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
