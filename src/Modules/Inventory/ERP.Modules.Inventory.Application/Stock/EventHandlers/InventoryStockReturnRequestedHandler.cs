using ERP.BuildingBlocks.Application.Inventory;
using ERP.SharedKernel.Domain;
using MediatR;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using StockItemEntity = global::ERP.Modules.Inventory.Domain.Stock.StockItem;

namespace ERP.Modules.Inventory.Application.Stock.EventHandlers;

/// <summary>
/// Consumes the shared `InventoryStockReturnRequested` notification - the "Inventory Return" step of
/// Sales' Return Request -> Inspection -> Inventory Return -> Credit Note -> Accounting flow. Returned
/// goods increase On-Hand Quantity as a new, distinctly-lotted StockItem (`StockItem.Receive`) rather
/// than restoring any prior reservation - once shipped, the original allocation was already consumed
/// (StockItem.Issue), so there is nothing to "give back" on that side of the ledger. The lot number
/// (`RETURN-{SourceEntityId}`) both documents the stock's provenance and is used as an idempotency key:
/// if this notification is ever redelivered for the same return, the matching lot already existing is
/// treated as a no-op rather than double-crediting stock.
/// </summary>
public sealed class InventoryStockReturnRequestedHandler(
    IStockItemRepository stockItemRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<InventoryStockReturnRequested>
{
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(InventoryStockReturnRequested notification, CancellationToken cancellationToken)
    {
        var receivedDate = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var line in notification.Lines)
        {
            var lotNumber = $"RETURN-{notification.SourceEntityId}";

            var existingLots = await stockItemRepository.GetAvailableAsync(notification.CompanyId, line.ProductId, notification.WarehouseId, cancellationToken);
            if (existingLots.Any(s => s.LotNumber == lotNumber))
            {
                continue;
            }

            var stockItem = StockItemEntity.Receive(
                notification.TenantId, notification.CompanyId, line.ProductId, notification.WarehouseId,
                lotNumber, null, null, receivedDate, line.Quantity, SystemActorId);

            stockItemRepository.Add(stockItem);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
