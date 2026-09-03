using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Instances;

public interface IWorkflowInstanceRepository : IRepository<WorkflowInstance, Guid>
{
    Task<IReadOnlyCollection<WorkflowInstance>> GetPendingApprovalAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
