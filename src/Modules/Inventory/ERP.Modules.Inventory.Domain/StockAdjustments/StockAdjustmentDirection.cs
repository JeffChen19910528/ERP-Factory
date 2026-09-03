namespace ERP.Modules.Inventory.Domain.StockAdjustments;

/// <summary>Never a boolean flag, never a signed Quantity. Kept as this aggregate's own vocabulary rather
/// than reusing Inventory.Domain.Transactions.InventoryTransactionDirection directly - the Application-layer
/// CompleteStockAdjustmentCommandHandler is the one place that translates Positive/Negative into In/Out at
/// the IInventoryPostingService.PostAdjustmentAsync posting boundary. See
/// docs/specifications/usecases/inventory/StockAdjustment.md's Architecture Notes.</summary>
public enum StockAdjustmentDirection
{
    Positive = 0,
    Negative = 1
}
