using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Queries.GetBatchAvailability;

/// <summary>Batch Availability - reads the matching StockItem row(s) for this Batch's own (ProductId,
/// BatchNumber) across every Warehouse. StockItem remains the sole source of truth for quantity.</summary>
public sealed record GetBatchAvailabilityQuery(Guid BatchId) : IQuery<BatchAvailabilityDto>;

public interface IBatchAvailabilityReadStore
{
    Task<BatchAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default);
}

public sealed class GetBatchAvailabilityQueryHandler(IBatchRepository batchRepository, IBatchAvailabilityReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetBatchAvailabilityQuery, BatchAvailabilityDto>
{
    public async Task<BatchAvailabilityDto> Handle(GetBatchAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);

        return await readStore.GetAvailabilityAsync(companyId, batch.ProductId, batch.BatchNumber, cancellationToken);
    }
}
