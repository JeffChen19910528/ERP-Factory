namespace ERP.Modules.Inventory.Domain.Lots;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Purely informational/traceability
/// this pass - never gates IInventoryPostingService's own posting methods (see
/// docs/specifications/usecases/inventory/LotManagement.md's "Lot lifecycle is independent from Inventory
/// Transactions" rule).</summary>
public enum LotStatus
{
    Active = 0,
    Quarantined = 1,
    Recalled = 2,
    Expired = 3,
    Closed = 4
}
