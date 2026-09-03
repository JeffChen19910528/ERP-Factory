using ERP.BuildingBlocks.Application.Inventory;
using ERP.SharedKernel.Domain;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Reservations.EventHandlers;

/// <summary>Consumes the shared `InventoryReservationReleaseRequested` notification - "Cancelled orders
/// automatically release reservations". If no reservation exists for the given source (e.g. it was
/// never allocated, or already released), this is a silent no-op.</summary>
public sealed class InventoryReservationReleaseRequestedHandler(
    IInventoryReservationRepository reservationRepository, IStockItemRepository stockItemRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<InventoryReservationReleaseRequested>
{
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(InventoryReservationReleaseRequested notification, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetBySourceAsync(notification.SourceModule, notification.SourceEntityId, cancellationToken);
        if (reservation is null)
        {
            return;
        }

        var activeAllocations = reservation.Allocations.Where(a => !a.IsReleased).ToList();

        reservation.Release(SystemActorId, notification.Reason);
        reservationRepository.Update(reservation);

        foreach (var allocation in activeAllocations)
        {
            var stockItem = await stockItemRepository.GetByIdAsync(allocation.StockItemId, cancellationToken);
            if (stockItem is null)
            {
                continue;
            }

            stockItem.ReleaseReservation(allocation.Quantity, SystemActorId);
            stockItemRepository.Update(stockItem);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
