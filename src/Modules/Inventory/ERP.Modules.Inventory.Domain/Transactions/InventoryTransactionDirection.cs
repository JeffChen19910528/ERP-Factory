namespace ERP.Modules.Inventory.Domain.Transactions;

/// <summary>Carries the sign of a transaction's effect on stock, kept separate from Quantity (always a
/// positive magnitude) so a stored negative value is never ambiguous between "signed by direction" and "a
/// bug" - see docs/specifications/usecases/inventory/StockLedgerFoundation.md's "InventoryTransaction shape"
/// section.</summary>
public enum InventoryTransactionDirection
{
    In = 0,
    Out = 1
}
