using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ExportBatches;

public interface IExportBatchRepository : IRepository<ExportBatch, Guid>
{
}
