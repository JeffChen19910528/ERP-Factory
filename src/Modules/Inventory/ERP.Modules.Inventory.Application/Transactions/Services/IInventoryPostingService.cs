using ERP.Modules.Inventory.Domain.Transactions;

namespace ERP.Modules.Inventory.Application.Transactions.Services;

public sealed record PostReceiptRequest(
    Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber,
    string? BatchNumber, DateOnly? ExpirationDate, DateOnly TransactionDate, string ReferenceType, Guid ReferenceId,
    string? Remark, Guid ActorId, IReadOnlyCollection<string>? SerialNumbers = null, decimal? UnitCost = null);

public sealed record PostIssueRequest(
    Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber,
    DateOnly TransactionDate, string ReferenceType, Guid ReferenceId, string? Remark, Guid ActorId, string? BatchNumber = null,
    IReadOnlyCollection<string>? SerialNumbers = null);

public sealed record PostAdjustmentRequest(
    Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber,
    InventoryTransactionDirection Direction, DateOnly TransactionDate, string ReferenceType, Guid ReferenceId,
    string? Remark, Guid ActorId, string? BatchNumber = null, IReadOnlyCollection<string>? SerialNumbers = null,
    decimal? UnitCost = null);

/// <summary>
/// The single place a Stock Ledger entry (InventoryTransaction) and its corresponding StockItem balance
/// change are created together - see docs/specifications/usecases/inventory/StockLedgerFoundation.md's
/// "Posting a Receipt updates StockItem through the existing aggregate" section. PostIssueAsync was
/// activated for Purchase Return's own "Return shall create Inventory Issue transactions" requirement (see
/// docs/specifications/usecases/purchase/PurchaseReturn.md). PostAdjustmentAsync was activated for Cycle
/// Count's own "Adjustment Proposal" requirement (see
/// docs/specifications/usecases/inventory/CycleCount.md) - the general-purpose, ad-hoc "Stock Adjustment"
/// feature named separately in PROGRESS.md's Phase 5 checklist remains a distinct, future capability that
/// will call this same method, not reimplement it.
/// </summary>
public interface IInventoryPostingService
{
    /// <summary>Idempotent by (ReferenceType, ReferenceId, ProductId, WarehouseId) - posting the same
    /// reference twice returns the original transaction's id unchanged, never double-crediting stock.</summary>
    Task<Guid> PostReceiptAsync(PostReceiptRequest request, CancellationToken cancellationToken = default);

    /// <summary>Decreases OnHandQuantity on an existing lot (via StockItem.AdjustOnHand, unchanged) -
    /// idempotent by the same (ReferenceType, ReferenceId, ProductId, WarehouseId) key. The caller already
    /// knows exactly which lot to decrease (e.g. Purchase Return copying it from the original Receipt), so
    /// this never needs a FIFO/FEFO selection algorithm. The existing reservation-fulfillment
    /// StockItem.Issue path (used by Shipment) is a distinct, unaffected capability.</summary>
    Task<Guid> PostIssueAsync(PostIssueRequest request, CancellationToken cancellationToken = default);

    /// <summary>Direction-aware: In increases OnHand on an existing lot or creates a new one (a Cycle Count
    /// can discover stock in a lot the ledger never knew about); Out decreases OnHand on an existing lot and
    /// requires sufficient OnHand. Idempotent by the same (ReferenceType, ReferenceId, ProductId, WarehouseId)
    /// key as Receipt/Issue.</summary>
    Task<Guid> PostAdjustmentAsync(PostAdjustmentRequest request, CancellationToken cancellationToken = default);
}
