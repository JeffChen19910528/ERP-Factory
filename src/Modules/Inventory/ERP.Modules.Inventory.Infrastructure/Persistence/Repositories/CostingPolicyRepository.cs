using Microsoft.EntityFrameworkCore;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class CostingPolicyRepository(InventoryDbContext dbContext) : EfRepository<CostingPolicyAggregate, Guid>(dbContext), ICostingPolicyRepository
{
    public async Task<CostingPolicyAggregate?> GetByProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        await dbContext.CostingPolicies.FirstOrDefaultAsync(
            p => p.CompanyId == companyId && p.ProductId == productId && p.WarehouseId == warehouseId, cancellationToken);

}
