using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Queries.GetReservationStatus;

/// <summary>By ReservationId, or by (SourceModule, SourceEntityId) when the caller only knows the
/// originating document (e.g. Sales querying by SalesOrderId) - exactly one of the two must be given.</summary>
public sealed record GetReservationStatusQuery(Guid? ReservationId, string? SourceModule, string? SourceEntityId) : IQuery<ReservationStatusDto>;

public sealed class GetReservationStatusQueryHandler(IInventoryReservationRepository reservationRepository)
    : IRequestHandler<GetReservationStatusQuery, ReservationStatusDto>
{
    public async Task<ReservationStatusDto> Handle(GetReservationStatusQuery request, CancellationToken cancellationToken)
    {
        var reservation = request.ReservationId is { } id
            ? await reservationRepository.GetByIdAsync(id, cancellationToken)
            : await reservationRepository.GetBySourceAsync(request.SourceModule!, request.SourceEntityId!, cancellationToken);

        if (reservation is null)
        {
            throw new EntityNotFoundException("InventoryReservation", request.ReservationId ?? (object)$"{request.SourceModule}/{request.SourceEntityId}");
        }

        return reservation.ToStatusDto();
    }
}
