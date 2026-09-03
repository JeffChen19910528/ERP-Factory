using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.CycleCounts;

public interface ICycleCountPlanRepository : IRepository<CycleCountPlan, Guid>
{
    Task<CycleCountPlan?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
