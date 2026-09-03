namespace ERP.Modules.Sales.Domain.SalesOrders;

/// <summary>
/// docs/knowledge/sales/sales-domain-knowledge.md lists the full lifecycle as Draft, Pending
/// Approval, Approved, Inventory Reserved, Partially Shipped, Fully Shipped, Partially Invoiced,
/// Completed, Cancelled, Closed ("Never use Boolean flags"). InventoryReserved/PartiallyShipped/
/// FullyShipped/PartiallyInvoiced/Completed require the Inventory and Finance modules (Phase 5+),
/// which do not exist yet - Sales never reaches into their data (module-boundary-standard.md), so
/// this phase implements the subset of the lifecycle achievable without them and documents the rest
/// as deferred in the module README.
/// </summary>
public enum SalesOrderStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4,
    Closed = 5
}
