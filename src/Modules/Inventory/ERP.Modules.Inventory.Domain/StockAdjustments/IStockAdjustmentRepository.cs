using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.StockAdjustments;

public interface IStockAdjustmentRepository : IRepository<StockAdjustment, Guid>
{
    Task<StockAdjustment?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
