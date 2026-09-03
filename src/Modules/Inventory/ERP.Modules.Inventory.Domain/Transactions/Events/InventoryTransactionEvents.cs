using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Transactions.Events;

/// <summary>
/// Raised on every InventoryTransaction (Receipt/Issue/Adjustment). Carries UnitCost (Phase 5.8 Inventory
/// Finance Readiness - added as a trailing, nullable field so no existing subscriber breaks) so a future
/// Finance module can compute the monetary amount of a movement without querying Inventory back - null for
/// an Issue, whose cost is always derived later by Cost Recalculation, never known at posting time.
/// </summary>
public sealed record InventoryTransactionPosted(
    Guid InventoryTransactionId, Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId,
    InventoryTransactionType TransactionType, InventoryTransactionDirection Direction, decimal Quantity,
    string ReferenceType, Guid ReferenceId, decimal? UnitCost = null) : DomainEvent;
