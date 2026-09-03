using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationHistory;

public sealed record GetReservationHistoryQuery(Guid ReservationId) : IQuery<IReadOnlyCollection<ReservationHistoryEntryDto>>;

public sealed class GetReservationHistoryQueryHandler(IInventoryReservationRepository reservationRepository)
    : IRequestHandler<GetReservationHistoryQuery, IReadOnlyCollection<ReservationHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<ReservationHistoryEntryDto>> Handle(GetReservationHistoryQuery request, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetByIdAsync(request.ReservationId, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryReservation", request.ReservationId);

        return reservation.History.OrderBy(h => h.OccurredAt)
            .Select(h => new ReservationHistoryEntryDto(h.Id, h.Action.ToString(), h.OperatorId, h.WarehouseId, h.LotNumber, h.SerialNumber, h.Quantity, h.Reason, h.OccurredAt))
            .ToArray();
    }
}
