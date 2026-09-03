using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Queries.GetLotReservations;

/// <summary>Lot Reservation - a read-only view of existing ReservationAllocation rows (owned by the
/// pre-existing InventoryReservation aggregate) matching this Lot's own (ProductId, LotNumber). Introduces
/// no new reservation-writing capability; InventoryReservation's own FIFO/FEFO allocation mechanism is
/// completely unchanged.</summary>
public sealed record GetLotReservationsQuery(Guid LotId) : IQuery<IReadOnlyCollection<LotReservationDto>>;

public interface ILotReservationsReadStore
{
    Task<IReadOnlyCollection<LotReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default);
}

public sealed class GetLotReservationsQueryHandler(ILotRepository lotRepository, ILotReservationsReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetLotReservationsQuery, IReadOnlyCollection<LotReservationDto>>
{
    public async Task<IReadOnlyCollection<LotReservationDto>> Handle(GetLotReservationsQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);

        return await readStore.GetReservationsAsync(companyId, lot.ProductId, lot.LotNumber, cancellationToken);
    }
}
