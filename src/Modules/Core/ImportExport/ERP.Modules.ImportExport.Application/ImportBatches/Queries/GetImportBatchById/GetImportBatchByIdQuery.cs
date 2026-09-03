using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.ImportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ImportBatches.Mapping;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetImportBatchById;

public sealed record GetImportBatchByIdQuery(Guid ImportBatchId) : IQuery<ImportBatchDto>;

public sealed class GetImportBatchByIdQueryHandler(IImportBatchRepository importBatchRepository)
    : IRequestHandler<GetImportBatchByIdQuery, ImportBatchDto>
{
    public async Task<ImportBatchDto> Handle(GetImportBatchByIdQuery request, CancellationToken cancellationToken)
    {
        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        return batch.ToDto();
    }
}
