using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Definitions;

public interface IWorkflowDefinitionRepository : IRepository<WorkflowDefinition, Guid>
{
    Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);
}
