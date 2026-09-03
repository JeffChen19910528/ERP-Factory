using Microsoft.EntityFrameworkCore;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class SerialRepository(InventoryDbContext dbContext) : EfRepository<SerialAggregate, Guid>(dbContext), ISerialRepository
{
    public async Task<SerialAggregate?> GetBySerialNumberAsync(Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default) =>
        await dbContext.Serials.FirstOrDefaultAsync(
            s => s.CompanyId == companyId && s.ProductId == productId && s.SerialNumber == serialNumber, cancellationToken);

}
