using Microsoft.EntityFrameworkCore;
using WarehouseEntity = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;
using IWarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Warehouse.Infrastructure.Persistence.Repositories;

public sealed class WarehouseRepository(WarehouseDbContext dbContext) : EfRepository<WarehouseEntity, Guid>(dbContext), IWarehouseRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Warehouses.AnyAsync(w => w.CompanyId == companyId && w.Code == code, cancellationToken);

    public async Task<WarehouseEntity?> GetDefaultAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Warehouses.FirstOrDefaultAsync(w => w.CompanyId == companyId && w.IsDefault, cancellationToken);

}
