using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.GoodsReceipts;

public interface IGoodsReceiptRepository : IRepository<GoodsReceipt, Guid>
{
    Task<GoodsReceipt?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
