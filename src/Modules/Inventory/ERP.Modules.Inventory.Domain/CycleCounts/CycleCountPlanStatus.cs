namespace ERP.Modules.Inventory.Domain.CycleCounts;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Approved and Completed are
/// deliberately separate states, mirroring PurchaseReturnStatus's own Approved/Returned split - approving a
/// plan is an authorization decision; posting the resulting Inventory Adjustments is a distinct, later,
/// explicit action (Complete). No separate "InProgress" state exists - counting happens while Draft, the
/// same way GoodsReceipt.RecordInspection happens while Draft. See
/// docs/specifications/usecases/inventory/CycleCount.md's "Status Lifecycle" reasoning.</summary>
public enum CycleCountPlanStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Completed = 3,
    Cancelled = 4
}
