using ERP.Modules.Inventory.Domain.Stock;

namespace ERP.Modules.Inventory.Domain.Reservations.Services;

/// <summary>
/// The "Reservation Policy" this feature requires: decides the order in which candidate StockItem
/// lots should be consumed to satisfy a requested quantity. A pure Domain Service (no I/O - it only
/// orders a list already loaded by the Application layer), per DDD's "Domain Services encapsulate
/// multi-entity logic without needing infrastructure" pattern already used by the platform's other
/// allocation-style code (SalesOrderApproval's IApprovalChainResolver, DiscountPolicyEvaluator).
/// </summary>
public interface IStockAllocationStrategy
{
    /// <summary>Orders `candidates` for consumption. FEFO (First-Expired-First-Out) is used whenever
    /// any candidate has an ExpirationDate ("if product supports expiration" - this platform has no
    /// per-Product "is perishable" flag, so the presence of an expiration date on the lot itself is the
    /// signal, not a separate Product attribute); otherwise FIFO (First-In-First-Out) by ReceivedDate.</summary>
    IReadOnlyList<StockItem> OrderForAllocation(IReadOnlyList<StockItem> candidates);
}
