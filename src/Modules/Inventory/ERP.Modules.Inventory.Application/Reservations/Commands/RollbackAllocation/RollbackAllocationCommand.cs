using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Commands.RollbackAllocation;

/// <summary>Partial, allocation-level rollback (e.g. correcting a bad lot pick) without releasing the
/// whole reservation - distinct from Release/Cancel's document-level rollback.</summary>
public sealed record RollbackAllocationCommand(Guid ReservationId, Guid AllocationId, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryReservation";
    public string Action => "RollbackAllocation";
    public string? EntityId => ReservationId.ToString();
}

public sealed class RollbackAllocationCommandValidator : AbstractValidator<RollbackAllocationCommand>
{
    public RollbackAllocationCommandValidator()
    {
        RuleFor(x => x.ReservationId).NotEmpty();
        RuleFor(x => x.AllocationId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class RollbackAllocationCommandHandler(
    IInventoryReservationRepository reservationRepository, IStockItemRepository stockItemRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<RollbackAllocationCommand>
{
    public async Task Handle(RollbackAllocationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetByIdAsync(request.ReservationId, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryReservation", request.ReservationId);

        var allocation = reservation.Allocations.FirstOrDefault(a => a.Id == request.AllocationId)
            ?? throw new EntityNotFoundException("ReservationAllocation", request.AllocationId);
        var quantity = allocation.Quantity;
        var stockItemId = allocation.StockItemId;

        reservation.RollbackAllocation(request.AllocationId, currentUser.UserId, request.Reason);
        reservationRepository.Update(reservation);

        var stockItem = await stockItemRepository.GetByIdAsync(stockItemId, cancellationToken)
            ?? throw new EntityNotFoundException("StockItem", stockItemId);
        stockItem.ReleaseReservation(quantity, currentUser.UserId);
        stockItemRepository.Update(stockItem);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
