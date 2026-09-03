namespace ERP.Modules.Inventory.Domain.StockAdjustments;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Approved and Completed are
/// deliberately separate states, mirroring CycleCountPlanStatus/PurchaseReturnStatus's own Approved/
/// Completed(Returned) split - approving a request is an authorization decision; posting the resulting
/// Inventory Adjustments is a distinct, later, explicit action (Complete). See
/// docs/specifications/usecases/inventory/StockAdjustment.md's "Status Lifecycle" rule.</summary>
public enum StockAdjustmentStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Completed = 3,
    Cancelled = 4
}
