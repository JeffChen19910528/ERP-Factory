using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Stock;

public interface IStockItemRepository : IRepository<StockItem, Guid>
{
    /// <summary>Candidate lots to allocate from, for FIFO/FEFO ordering by the caller
    /// (IStockAllocationStrategy) - only lots with AvailableQuantity > 0 at the given Product/Warehouse.</summary>
    Task<IReadOnlyList<StockItem>> GetAvailableAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    Task<decimal> GetAvailableQuantityAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    Task<decimal> GetOnHandQuantityAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    /// <summary>Exact lot match regardless of availability - used by IInventoryPostingService.PostReceiptAsync
    /// to decide "new lot vs. existing lot" for a Receipt, unlike GetAvailableAsync which excludes fully-
    /// reserved lots (a Receipt against a fully-reserved lot must still increase that lot's own OnHand, not
    /// create a duplicate row).</summary>
    Task<StockItem?> GetByLotAsync(Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, CancellationToken cancellationToken = default);

    /// <summary>Every lot for a Product/Warehouse regardless of availability - backs Stock Balance
    /// Calculation's cross-lot aggregation (GetStockBalanceQuery), unlike GetAvailableAsync which excludes
    /// fully-reserved lots.</summary>
    Task<IReadOnlyList<StockItem>> GetAllLotsAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}
