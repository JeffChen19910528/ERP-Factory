using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Transactions;

public interface IInventoryTransactionRepository : IRepository<InventoryTransaction, Guid>
{
    /// <summary>Backs the idempotency guard IInventoryPostingService.PostReceiptAsync applies before ever
    /// creating a new transaction - see the spec's "Idempotency by reference" section.</summary>
    Task<InventoryTransaction?> GetByReferenceAsync(
        Guid companyId, string referenceType, Guid referenceId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    /// <summary>The full replay input for Cost Recalculation - every transaction for one Product/Warehouse,
    /// ordered deterministically (TransactionDate, then CreatedAt, then Id as a final tie-break) so that
    /// recalculating twice against unchanged history always replays in the same order and produces identical
    /// results (see docs/specifications/usecases/inventory/InventoryCosting.md's reproducibility
    /// requirement).</summary>
    Task<IReadOnlyList<InventoryTransaction>> GetOrderedByProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}
