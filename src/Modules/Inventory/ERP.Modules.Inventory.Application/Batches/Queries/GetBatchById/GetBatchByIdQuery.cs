using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Mapping;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Queries.GetBatchById;

public sealed record GetBatchByIdQuery(Guid BatchId) : IQuery<BatchDto>;

public sealed class GetBatchByIdQueryHandler(IBatchRepository batchRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBatchByIdQuery, BatchDto>
{
    public async Task<BatchDto> Handle(GetBatchByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);

        return batch.ToDto();
    }
}
