using Microsoft.EntityFrameworkCore;
using PriceListEntity = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;
using IPriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.PriceList.Infrastructure.Persistence.Repositories;

public sealed class PriceListRepository(PriceListDbContext dbContext) : EfRepository<PriceListEntity, Guid>(dbContext), IPriceListRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.PriceLists.AnyAsync(p => p.CompanyId == companyId && p.Code == code, cancellationToken);

}
