using System.Text.Json;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetValidationReport;

public sealed record GetValidationReportQuery(Guid ImportBatchId) : IQuery<ImportValidationReport>;

public sealed class GetValidationReportQueryHandler(IImportBatchRepository importBatchRepository)
    : IRequestHandler<GetValidationReportQuery, ImportValidationReport>
{
    public async Task<ImportValidationReport> Handle(GetValidationReportQuery request, CancellationToken cancellationToken)
    {
        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        if (batch.ValidationReportJson is null)
        {
            throw new BusinessRuleViolationException("IMPORT_BATCH_NOT_VALIDATED", "This import batch has not been validated yet.");
        }

        return JsonSerializer.Deserialize<ImportValidationReport>(batch.ValidationReportJson)!;
    }
}
