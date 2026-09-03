using ERP.Modules.ImportExport.Application.ExportBatches.Dtos;
using ERP.Modules.ImportExport.Domain.ExportBatches;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Mapping;

public static class ExportBatchMapping
{
    public static ExportBatchDto ToDto(this ExportBatch batch) => new(
        batch.Id, batch.EntityKey, batch.Status.ToString(), batch.Format.ToString(),
        batch.RequestedBy, batch.RequestedByName, batch.RequestedAt, batch.CompletedAt, batch.IsAsync, batch.ErrorMessage);
}
