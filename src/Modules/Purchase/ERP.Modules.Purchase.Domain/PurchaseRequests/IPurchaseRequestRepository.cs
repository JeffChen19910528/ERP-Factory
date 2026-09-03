using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseRequests;

public interface IPurchaseRequestRepository : IRepository<PurchaseRequest, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<PurchaseRequest?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
