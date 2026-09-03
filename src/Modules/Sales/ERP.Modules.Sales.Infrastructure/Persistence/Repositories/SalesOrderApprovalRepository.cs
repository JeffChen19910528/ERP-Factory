using Microsoft.EntityFrameworkCore;
using ISalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using SalesOrderApprovalEntity = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class SalesOrderApprovalRepository(SalesDbContext dbContext) : EfRepository<SalesOrderApprovalEntity, Guid>(dbContext), ISalesOrderApprovalRepository
{
    public async Task<SalesOrderApprovalEntity?> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default) =>
        await dbContext.SalesOrderApprovals.FirstOrDefaultAsync(a => a.SalesOrderId == salesOrderId, cancellationToken);

    public async Task<SalesOrderApprovalEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.SalesOrderApprovals.FirstOrDefaultAsync(a => a.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
