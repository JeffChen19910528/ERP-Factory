using ERP.Modules.Workflow.Domain.Definitions;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Workflow.Infrastructure.Persistence.Repositories;

public sealed class WorkflowDefinitionRepository(WorkflowDbContext dbContext) : EfRepository<WorkflowDefinition, Guid>(dbContext), IWorkflowDefinitionRepository
{
    public Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.WorkflowDefinitions.AnyAsync(w => w.TenantId == tenantId && w.Code == code, cancellationToken);

}
