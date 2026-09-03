using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.Reporting.Application.Export;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Queries.GetExportResult;

public sealed record GetExportResultQuery(Guid ExportBatchId) : IQuery<ReportResultFile>;

public sealed class GetExportResultQueryHandler(IExportBatchRepository exportBatchRepository, IImportExportFileStorage storage)
    : IRequestHandler<GetExportResultQuery, ReportResultFile>
{
    public async Task<ReportResultFile> Handle(GetExportResultQuery request, CancellationToken cancellationToken)
    {
        var batch = await exportBatchRepository.GetByIdAsync(request.ExportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ExportBatch", request.ExportBatchId);

        if (batch.Status != ExportBatchStatus.Completed || batch.ResultFileReference is null)
        {
            throw new BusinessRuleViolationException("EXPORT_BATCH_NOT_COMPLETED", "This export batch has not completed yet.");
        }

        var stored = await storage.ReadAsync(batch.ResultFileReference, cancellationToken);
        return new ReportResultFile(stored.Content, stored.ContentType, stored.FileName);
    }
}
