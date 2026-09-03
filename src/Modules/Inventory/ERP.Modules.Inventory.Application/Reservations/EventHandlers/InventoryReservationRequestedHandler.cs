using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using InventoryReservationAggregate = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;

namespace ERP.Modules.Inventory.Application.Reservations.EventHandlers;

/// <summary>
/// Consumes the shared `InventoryReservationRequested` notification (published by Sales after
/// SalesOrder.Approve() - "Only approved Sales Orders can reserve inventory") - the event-driven half
/// of this feature's integration requirement, alongside the direct `ReserveInventoryCommand` API.
/// Uses the same `IReservationAllocationService` so both paths allocate identically. A system actor id
/// is used since there is no per-request user context available to a cross-module event handler (same
/// pattern as SalesOrderWorkflowOutcomeHandler/QuotationWorkflowOutcomeHandler in Sales).
/// </summary>
public sealed class InventoryReservationRequestedHandler(
    IInventoryReservationRepository reservationRepository, IReservationAllocationService allocationService, IUnitOfWork unitOfWork)
    : INotificationHandler<InventoryReservationRequested>
{
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(InventoryReservationRequested notification, CancellationToken cancellationToken)
    {
        var existing = await reservationRepository.GetBySourceAsync(notification.SourceModule, notification.SourceEntityId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        var reservation = InventoryReservationAggregate.Create(
            notification.TenantId, notification.CompanyId, notification.SourceModule, notification.SourceEntityId,
            notification.WarehouseId, notification.Priority, notification.ExpiresAt,
            notification.Lines.Select(l => (l.ProductId, l.Quantity, l.WarehouseId)).ToArray(), SystemActorId);

        await allocationService.AllocateAsync(reservation, SystemActorId, cancellationToken);

        reservationRepository.Add(reservation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
