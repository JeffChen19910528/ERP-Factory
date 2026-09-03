using Microsoft.EntityFrameworkCore;
using IPurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;
using PurchaseRequestEntity = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

public sealed class PurchaseRequestRepository(PurchaseDbContext dbContext) : EfRepository<PurchaseRequestEntity, Guid>(dbContext), IPurchaseRequestRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.PurchaseRequests.AnyAsync(r => r.CompanyId == companyId && r.Code == code, cancellationToken);

    public async Task<PurchaseRequestEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.PurchaseRequests.FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
