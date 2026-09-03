using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Queries.GetBatchReservations;

/// <summary>Batch Reservation - a read-only view of existing ReservationAllocation rows (owned by the
/// pre-existing InventoryReservation aggregate) matching this Batch's own (ProductId, BatchNumber).
/// Introduces no new reservation-writing capability.</summary>
public sealed record GetBatchReservationsQuery(Guid BatchId) : IQuery<IReadOnlyCollection<BatchReservationDto>>;

public interface IBatchReservationsReadStore
{
    Task<IReadOnlyCollection<BatchReservationDto>> GetReservationsAsync(
        Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default);
}

public sealed class GetBatchReservationsQueryHandler(IBatchRepository batchRepository, IBatchReservationsReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetBatchReservationsQuery, IReadOnlyCollection<BatchReservationDto>>
{
    public async Task<IReadOnlyCollection<BatchReservationDto>> Handle(GetBatchReservationsQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);

        return await readStore.GetReservationsAsync(companyId, batch.ProductId, batch.BatchNumber, cancellationToken);
    }
}
