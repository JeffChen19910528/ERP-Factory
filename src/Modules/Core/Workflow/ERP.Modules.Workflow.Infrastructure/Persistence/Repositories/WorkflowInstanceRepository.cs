using ERP.Modules.Workflow.Domain.Instances;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Workflow.Infrastructure.Persistence.Repositories;

public sealed class WorkflowInstanceRepository(WorkflowDbContext dbContext) : EfRepository<WorkflowInstance, Guid>(dbContext), IWorkflowInstanceRepository
{
    public async Task<IReadOnlyCollection<WorkflowInstance>> GetPendingApprovalAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        await dbContext.WorkflowInstances
            .Where(w => w.TenantId == tenantId && w.State == WorkflowState.PendingApproval)
            .ToListAsync(cancellationToken);

}
