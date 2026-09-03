using Microsoft.EntityFrameworkCore;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class BatchRepository(InventoryDbContext dbContext) : EfRepository<BatchAggregate, Guid>(dbContext), IBatchRepository
{
    public async Task<BatchAggregate?> GetByBatchNumberAsync(Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default) =>
        await dbContext.Batches.FirstOrDefaultAsync(
            b => b.CompanyId == companyId && b.ProductId == productId && b.BatchNumber == batchNumber, cancellationToken);

}
