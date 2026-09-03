namespace ERP.Modules.Inventory.Domain.Serials;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Identical five-state shape to
/// Lots.LotStatus/Batches.BatchStatus - purely informational/traceability this pass, never gates
/// IInventoryPostingService's own posting methods.</summary>
public enum SerialStatus
{
    Active = 0,
    Quarantined = 1,
    Recalled = 2,
    Expired = 3,
    Closed = 4
}
