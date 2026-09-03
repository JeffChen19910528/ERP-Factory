using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Costing;

public interface ICostLayerRepository : IRepository<CostLayer, Guid>
{
    /// <summary>Ordered oldest-first - the FIFO consumption order.</summary>
    Task<IReadOnlyList<CostLayer>> GetByProductWarehouseAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    /// <summary>Full-replace semantics for Cost Recalculation - existing layers for this Product/Warehouse
    /// are entirely removed before the replay rebuilds them from scratch, which is what keeps recalculation
    /// reproducible rather than incrementally drifting.</summary>
    Task RemoveAllForProductWarehouseAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}
