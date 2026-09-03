using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Queries.GetSerialReservations;

/// <summary>Serial Reservation - a read-only view of existing ReservationAllocation rows whose own
/// SerialNumbers collection contains this Serial's SerialNumber. Introduces no new reservation-writing
/// capability.</summary>
public sealed record GetSerialReservationsQuery(Guid SerialId) : IQuery<IReadOnlyCollection<SerialReservationDto>>;

public interface ISerialReservationsReadStore
{
    Task<IReadOnlyCollection<SerialReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default);
}

public sealed class GetSerialReservationsQueryHandler(ISerialRepository serialRepository, ISerialReservationsReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetSerialReservationsQuery, IReadOnlyCollection<SerialReservationDto>>
{
    public async Task<IReadOnlyCollection<SerialReservationDto>> Handle(GetSerialReservationsQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);

        return await readStore.GetReservationsAsync(companyId, serial.ProductId, serial.SerialNumber, cancellationToken);
    }
}
