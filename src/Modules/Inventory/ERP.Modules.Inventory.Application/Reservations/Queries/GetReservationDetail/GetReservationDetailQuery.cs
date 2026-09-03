using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationDetail;

public sealed record GetReservationDetailQuery(Guid ReservationId) : IQuery<InventoryReservationDto>;

public sealed class GetReservationDetailQueryHandler(IInventoryReservationRepository reservationRepository)
    : IRequestHandler<GetReservationDetailQuery, InventoryReservationDto>
{
    public async Task<InventoryReservationDto> Handle(GetReservationDetailQuery request, CancellationToken cancellationToken)
    {
        var reservation = await reservationRepository.GetByIdAsync(request.ReservationId, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryReservation", request.ReservationId);

        return reservation.ToDto();
    }
}
