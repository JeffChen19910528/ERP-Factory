using ERP.Modules.Inventory.Domain.Stock;

namespace ERP.Modules.Inventory.Domain.Reservations.Services;

/// <summary>Default (and only) implementation - see IStockAllocationStrategy's doc comment. Registered
/// behind the interface so a more elaborate policy (e.g. a real per-Product perishability flag once
/// Product gains one) can replace it without touching ReserveInventoryCommandHandler.</summary>
public sealed class FifoFefoAllocationStrategy : IStockAllocationStrategy
{
    public IReadOnlyList<StockItem> OrderForAllocation(IReadOnlyList<StockItem> candidates)
    {
        var usesFefo = candidates.Any(c => c.ExpirationDate.HasValue);

        return usesFefo
            ? candidates.OrderBy(c => c.ExpirationDate ?? DateOnly.MaxValue).ThenBy(c => c.ReceivedDate).ToList()
            : candidates.OrderBy(c => c.ReceivedDate).ToList();
    }
}
