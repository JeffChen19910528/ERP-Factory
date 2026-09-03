using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using MediatR;

namespace ERP.Modules.Finance.Application.InventoryEventHandlers;

/// <summary>
/// Subscribes to Inventory Finance Readiness' own shared, cross-module InventoryCostAdjusted notification
/// (Business Rule 10/11, docs/specifications/usecases/finance/GeneralLedger.md) - always carries a usable
/// amount (Amount). No Direction concept for this event type.
/// </summary>
public sealed class InventoryCostAdjustedHandler(AutomaticPostingResolver resolver) : INotificationHandler<InventoryCostAdjusted>
{
    public Task Handle(InventoryCostAdjusted notification, CancellationToken cancellationToken)
    {
        var amount = Math.Abs(notification.Amount);

        return resolver.TryPostAsync(
            notification.CompanyId, nameof(InventoryCostAdjusted), null, amount, DateOnly.FromDateTime(notification.AdjustedAt.UtcDateTime),
            $"Automatic posting for Inventory Cost Adjustment {notification.CostAdjustmentId}", "Inventory.CostAdjustment",
            notification.CostAdjustmentId, cancellationToken);
    }
}
