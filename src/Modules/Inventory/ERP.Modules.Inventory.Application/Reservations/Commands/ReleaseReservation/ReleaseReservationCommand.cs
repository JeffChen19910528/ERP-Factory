using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Commands.ReleaseReservation;

/// <summary>Reversible: for every still-active allocation, rolls the corresponding StockItem's
/// ReservedQuantity back down (restoring AvailableQuantity) before marking the reservation Released.</summary>
public sealed record ReleaseReservationCommand(Guid ReservationId, string? Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryReservation";
    public string Action => "Release";
    public string? EntityId => ReservationId.ToString();
}

public sealed class ReleaseReservationCommandValidator : AbstractValidator<ReleaseReservationCommand>
{
    public ReleaseReservationCommandValidator() => RuleFor(x => x.ReservationId).NotEmpty();
}

public sealed class ReleaseReservationCommandHandler(
    IInventoryReservationRepository reservationRepository, IStockItemRepository stockItemRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReleaseReservationCommand>
{
    public async Task Handle(ReleaseReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetByIdAsync(request.ReservationId, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryReservation", request.ReservationId);

        var activeAllocations = reservation.Allocations.Where(a => !a.IsReleased).ToList();

        reservation.Release(currentUser.UserId, request.Reason);
        reservationRepository.Update(reservation);

        foreach (var allocation in activeAllocations)
        {
            var stockItem = await stockItemRepository.GetByIdAsync(allocation.StockItemId, cancellationToken)
                ?? throw new EntityNotFoundException("StockItem", allocation.StockItemId);

            stockItem.ReleaseReservation(allocation.Quantity, currentUser.UserId);
            stockItemRepository.Update(stockItem);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
