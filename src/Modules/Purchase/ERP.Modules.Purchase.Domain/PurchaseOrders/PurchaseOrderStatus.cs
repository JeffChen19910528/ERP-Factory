namespace ERP.Modules.Purchase.Domain.PurchaseOrders;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). `PartiallyReceived`/`Closed` are
/// deliberately not modeled this pass - see docs/specifications/usecases/purchase/PurchaseOrder.md's "Status
/// Lifecycle" section: no command in this feature transitions into them, and inventing unreachable enum
/// values would violate "no stub"/"no placeholder". A future Goods Receipt feature will extend this enum
/// when it is actually built.</summary>
public enum PurchaseOrderStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
