using ERP.Modules.ImportExport.Application.ImportBatches.Dtos;
using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Mapping;

public static class ImportBatchMapping
{
    public static ImportBatchDto ToDto(this ImportBatch batch) => new(
        batch.Id,
        batch.EntityKey,
        batch.OriginalFileName,
        batch.Format.ToString(),
        batch.Status.ToString(),
        batch.RequestedBy,
        batch.RequestedByName,
        batch.UploadedAt,
        batch.ValidatedAt,
        batch.TotalRowCount,
        batch.ValidRowCount,
        batch.InvalidRowCount,
        batch.CommittedAt,
        batch.CommittedRowCount,
        batch.FailedRowCount,
        batch.RolledBackAt,
        batch.ErrorMessage,
        batch.Rows
            .OrderBy(r => r.RowNumber)
            .Select(r => new ImportBatchRowDto(r.RowNumber, r.Operation.ToString(), r.EntityId, r.ErrorMessage, r.IsRolledBack, r.RollbackErrorMessage))
            .ToList());
}
