using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseOrders;

public interface IPurchaseOrderRepository : IRepository<PurchaseOrder, Guid>
{
    Task<PurchaseOrder?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
