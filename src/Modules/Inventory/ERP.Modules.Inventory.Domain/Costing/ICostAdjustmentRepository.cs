using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Costing;

public interface ICostAdjustmentRepository : IRepository<CostAdjustment, Guid>
{
    Task<IReadOnlyList<CostAdjustment>> SearchByProductWarehouseAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}
