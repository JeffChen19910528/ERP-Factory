using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Commands.CancelReservation;

/// <summary>Semantically "the whole request is void" (e.g. its source Sales Order was cancelled),
/// as distinct from Release ("no longer needed, freed for reallocation") - both roll back stock
/// identically; see ReleaseReservationCommandHandler for the rollback mechanics.</summary>
public sealed record CancelReservationCommand(Guid ReservationId, string? Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryReservation";
    public string Action => "Cancel";
    public string? EntityId => ReservationId.ToString();
}

public sealed class CancelReservationCommandValidator : AbstractValidator<CancelReservationCommand>
{
    public CancelReservationCommandValidator() => RuleFor(x => x.ReservationId).NotEmpty();
}

public sealed class CancelReservationCommandHandler(
    IInventoryReservationRepository reservationRepository, IStockItemRepository stockItemRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelReservationCommand>
{
    public async Task Handle(CancelReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetByIdAsync(request.ReservationId, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryReservation", request.ReservationId);

        var activeAllocations = reservation.Allocations.Where(a => !a.IsReleased).ToList();

        reservation.Cancel(currentUser.UserId, request.Reason);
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
