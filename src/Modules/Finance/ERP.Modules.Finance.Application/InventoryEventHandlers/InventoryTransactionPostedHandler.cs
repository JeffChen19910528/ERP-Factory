using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using MediatR;

namespace ERP.Modules.Finance.Application.InventoryEventHandlers;

/// <summary>
/// Subscribes to Inventory Finance Readiness' own shared, cross-module InventoryTransactionPosted
/// notification (Business Rule 10/11, docs/specifications/usecases/finance/GeneralLedger.md) - references
/// only ERP.BuildingBlocks.Application.Inventory, never ERP.Modules.Inventory.*. Only a Receipt with a
/// populated UnitCost carries a usable amount (Issue's own cost is always null - derived later by Cost
/// Recalculation, a documented gap, never invented here).
/// </summary>
public sealed class InventoryTransactionPostedHandler(AutomaticPostingResolver resolver) : INotificationHandler<InventoryTransactionPosted>
{
    public Task Handle(InventoryTransactionPosted notification, CancellationToken cancellationToken)
    {
        var amount = notification.UnitCost.HasValue ? notification.UnitCost.Value * notification.Quantity : (decimal?)null;

        return resolver.TryPostAsync(
            notification.CompanyId, nameof(InventoryTransactionPosted), notification.Direction, amount,
            DateOnly.FromDateTime(DateTime.UtcNow),
            $"Automatic posting for Inventory {notification.TransactionType} {notification.InventoryTransactionId}",
            "Inventory.InventoryTransaction", notification.InventoryTransactionId, cancellationToken);
    }
}
