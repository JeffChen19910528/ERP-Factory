using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Costing;

public interface ICostingPolicyRepository : IRepository<CostingPolicy, Guid>
{
    Task<CostingPolicy?> GetByProductWarehouseAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}
