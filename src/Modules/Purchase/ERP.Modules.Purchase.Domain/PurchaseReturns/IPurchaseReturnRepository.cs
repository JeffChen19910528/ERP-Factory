using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseReturns;

public interface IPurchaseReturnRepository : IRepository<PurchaseReturn, Guid>
{
    Task<PurchaseReturn?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
