using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using MediatR;

namespace ERP.Modules.Finance.Application.InventoryEventHandlers;

/// <summary>
/// Subscribes to Inventory Finance Readiness' own shared, cross-module InventoryValuePosted notification
/// (Business Rule 10/11, docs/specifications/usecases/finance/GeneralLedger.md) - always carries a usable
/// amount (AverageCost x OnHandQuantity), the practical primary automatic posting trigger this sprint. No
/// Direction concept for this event type.
/// </summary>
public sealed class InventoryValuePostedHandler(AutomaticPostingResolver resolver) : INotificationHandler<InventoryValuePosted>
{
    public Task Handle(InventoryValuePosted notification, CancellationToken cancellationToken)
    {
        var amount = notification.AverageCost * notification.OnHandQuantity;

        return resolver.TryPostAsync(
            notification.CompanyId, nameof(InventoryValuePosted), null, amount, DateOnly.FromDateTime(notification.RecalculatedAt.UtcDateTime),
            $"Automatic posting for Inventory Value Recalculation {notification.CostingPolicyId}", "Inventory.CostingPolicy",
            notification.CostingPolicyId, cancellationToken);
    }
}
