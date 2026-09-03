using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.StockTransfers;

public interface IStockTransferRepository : IRepository<StockTransfer, Guid>
{
    Task<StockTransfer?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
