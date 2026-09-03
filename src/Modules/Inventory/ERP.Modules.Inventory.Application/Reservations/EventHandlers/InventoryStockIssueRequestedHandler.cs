using ERP.BuildingBlocks.Application.Inventory;
using ERP.SharedKernel.Domain;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Reservations.EventHandlers;

/// <summary>
/// Consumes the shared `InventoryStockIssueRequested` notification (published by Sales' Shipment
/// feature once a Shipment ships - "Shipment shall decrease On-Hand Quantity. Shipment shall consume
/// Reserved Quantity."). Finds the reservation this shipment was drawn from (by SourceModule/
/// SourceEntityId, the same correlation `InventoryReservationRequestedHandler` establishes), issues
/// stock from the allocations backing each requested product/quantity (oldest allocation first, same
/// FIFO/FEFO ordering the original allocation pass used), and - if this was the shipment that
/// completes the order - releases whatever remains unfulfilled ("Shipment shall automatically release
/// remaining reservation when shipment is completed"). A system actor id is used since there is no
/// per-request user context available to a cross-module event handler.
/// </summary>
public sealed class InventoryStockIssueRequestedHandler(
    IInventoryReservationRepository reservationRepository, IStockItemRepository stockItemRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<InventoryStockIssueRequested>
{
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(InventoryStockIssueRequested notification, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetBySourceAsync(notification.SourceModule, notification.SourceEntityId, cancellationToken);
        if (reservation is null)
        {
            return;
        }

        foreach (var issueLine in notification.Lines)
        {
            var remaining = issueLine.Quantity;

            var candidateAllocations = reservation.Allocations
                .Where(a => a.ProductId == issueLine.ProductId && !a.IsReleased && a.RemainingToFulfill > 0)
                .OrderBy(a => a.LineNumber)
                .ToList();

            foreach (var allocation in candidateAllocations)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var take = Math.Min(remaining, allocation.RemainingToFulfill);

                var stockItem = await stockItemRepository.GetByIdAsync(allocation.StockItemId, cancellationToken);
                if (stockItem is null)
                {
                    continue;
                }

                stockItem.Issue(take, SystemActorId);
                stockItemRepository.Update(stockItem);

                reservation.FulfillAllocation(allocation.Id, take, SystemActorId);
                remaining -= take;
            }
        }

        if (notification.ReleaseRemainingReservation)
        {
            foreach (var allocation in reservation.Allocations.Where(a => !a.IsReleased && a.RemainingToFulfill > 0))
            {
                var stockItem = await stockItemRepository.GetByIdAsync(allocation.StockItemId, cancellationToken);
                if (stockItem is null)
                {
                    continue;
                }

                stockItem.ReleaseReservation(allocation.RemainingToFulfill, SystemActorId);
                stockItemRepository.Update(stockItem);
            }

            reservation.CompleteFulfillment(SystemActorId, "Shipment completed - releasing remaining reservation.");
        }

        reservationRepository.Update(reservation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
