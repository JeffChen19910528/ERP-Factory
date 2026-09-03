using ERP.SharedKernel.Domain;

namespace ERP.Modules.Warehouse.Domain.Warehouses;

public interface IWarehouseRepository : IRepository<Warehouse, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<Warehouse?> GetDefaultAsync(Guid companyId, CancellationToken cancellationToken = default);
}
