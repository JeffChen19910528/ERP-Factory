using Microsoft.EntityFrameworkCore;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class LotRepository(InventoryDbContext dbContext) : EfRepository<LotAggregate, Guid>(dbContext), ILotRepository
{
    public async Task<LotAggregate?> GetByLotNumberAsync(Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default) =>
        await dbContext.Lots.FirstOrDefaultAsync(
            l => l.CompanyId == companyId && l.ProductId == productId && l.LotNumber == lotNumber, cancellationToken);

}
