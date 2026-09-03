namespace ERP.Modules.Inventory.Domain.Batches;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Identical five-state shape to
/// Lots.LotStatus - purely informational/traceability this pass, never gates
/// IInventoryPostingService's own posting methods (see
/// docs/specifications/usecases/inventory/BatchManagement.md's "Batch lifecycle remains independent from
/// Inventory Transactions" rule).</summary>
public enum BatchStatus
{
    Active = 0,
    Quarantined = 1,
    Recalled = 2,
    Expired = 3,
    Closed = 4
}
