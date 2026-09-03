using Microsoft.EntityFrameworkCore;
using BinAggregate = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class BinRepository(WarehouseManagementDbContext dbContext) : EfRepository<BinAggregate, Guid>(dbContext), IBinRepository
{
    public async Task<bool> ExistsWithCodeInWarehouseAsync(
        Guid warehouseId, string code, Guid? excludeBinId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        return await dbContext.Bins.AnyAsync(
            b => b.WarehouseId == warehouseId && b.Code == normalizedCode && (excludeBinId == null || b.Id != excludeBinId),
            cancellationToken);
    }

    public async Task<BinAggregate?> GetByCodeAsync(Guid warehouseId, string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await dbContext.Bins.FirstOrDefaultAsync(b => b.WarehouseId == warehouseId && b.Code == normalizedCode, cancellationToken);
    }

}
