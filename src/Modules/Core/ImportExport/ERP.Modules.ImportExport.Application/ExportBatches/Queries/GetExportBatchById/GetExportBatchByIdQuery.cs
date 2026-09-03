using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.ExportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ExportBatches.Mapping;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Queries.GetExportBatchById;

public sealed record GetExportBatchByIdQuery(Guid ExportBatchId) : IQuery<ExportBatchDto>;

public sealed class GetExportBatchByIdQueryHandler(IExportBatchRepository exportBatchRepository)
    : MediatR.IRequestHandler<GetExportBatchByIdQuery, ExportBatchDto>
{
    public async Task<ExportBatchDto> Handle(GetExportBatchByIdQuery request, CancellationToken cancellationToken)
    {
        var batch = await exportBatchRepository.GetByIdAsync(request.ExportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ExportBatch", request.ExportBatchId);

        return batch.ToDto();
    }
}
