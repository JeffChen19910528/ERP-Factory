using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Costing.Events;

public sealed record CostingPolicyCreated(Guid CostingPolicyId, Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId) : DomainEvent;

public sealed record CostingPolicyMethodChanged(Guid CostingPolicyId) : DomainEvent;

/// <summary>
/// Raised whenever Cost Recalculation actually changes CostingPolicy's own persisted valuation snapshot -
/// this is the Inventory Finance Readiness integration point (Phase 5.8): a future Finance module subscribes
/// to this event to post an inventory revaluation/COGS Journal Entry, without Inventory ever depending on
/// Finance (module-boundary-standard.md's "Cross-module business changes must use Events" rule). Carries
/// everything a Journal Entry needs - the valued quantity, the resulting cost, the total monetary value, and
/// the currency it is denominated in - so Finance never has to query Inventory back to build its posting.
/// Never raised for Standard Cost (which is never replayed/persisted - see CostingPolicy.ApplyRecalculationSnapshot).
/// </summary>
public sealed record InventoryValuePosted(
    Guid CostingPolicyId, Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId, CostingMethod Method,
    decimal OnHandQuantity, decimal AverageCost, decimal TotalValue, Guid? CurrencyId, DateTimeOffset RecalculatedAt) : DomainEvent;

/// <summary>
/// Raised whenever a CostAdjustment is created - the Inventory Finance Readiness integration point (Phase
/// 5.8) for manual monetary corrections. A future Finance module subscribes to this event to post the
/// corresponding write-down/write-up Journal Entry; Inventory never creates one itself (see
/// docs/specifications/usecases/inventory/InventoryFinanceReadiness.md).
/// </summary>
public sealed record InventoryCostAdjusted(
    Guid CostAdjustmentId, Guid TenantId, Guid CompanyId, Guid ProductId, Guid WarehouseId, decimal Amount,
    Guid? CurrencyId, string Reason, DateTimeOffset AdjustedAt) : DomainEvent;
