namespace ERP.Modules.Inventory.Domain.Transactions;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Receipt (Phase 4.5), Issue (Purchase
/// Return), and Adjustment (Cycle Count) are each activated by their own consuming feature - see
/// docs/specifications/usecases/inventory/StockLedgerFoundation.md,
/// docs/specifications/usecases/purchase/PurchaseReturn.md, and
/// docs/specifications/usecases/inventory/CycleCount.md.</summary>
public enum InventoryTransactionType
{
    Receipt = 0,
    Issue = 1,
    Adjustment = 2
}
