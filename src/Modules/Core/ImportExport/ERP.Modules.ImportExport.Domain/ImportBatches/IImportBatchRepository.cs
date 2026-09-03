using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ImportBatches;

public interface IImportBatchRepository : IRepository<ImportBatch, Guid>
{
}
