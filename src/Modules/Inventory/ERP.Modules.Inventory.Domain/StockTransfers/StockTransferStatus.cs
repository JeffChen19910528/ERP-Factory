namespace ERP.Modules.Inventory.Domain.StockTransfers;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Approved and Completed are
/// deliberately separate states, mirroring StockAdjustmentStatus/CycleCountPlanStatus exactly - approving a
/// request is an authorization decision; posting the resulting Issue+Receipt transactions is a distinct,
/// later, explicit action (Complete). See
/// docs/specifications/usecases/inventory/StockTransfer.md's "Status Lifecycle" rule.</summary>
public enum StockTransferStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Completed = 3,
    Cancelled = 4
}
