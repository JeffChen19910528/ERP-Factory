using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Batches;

public interface IBatchRepository : IRepository<Batch, Guid>
{
    Task<Batch?> GetByBatchNumberAsync(Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default);
}
