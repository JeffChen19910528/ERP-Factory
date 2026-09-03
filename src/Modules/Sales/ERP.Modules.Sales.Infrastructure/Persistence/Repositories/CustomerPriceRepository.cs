using Microsoft.EntityFrameworkCore;
using ICustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;
using CustomerPriceEntity = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class CustomerPriceRepository(SalesDbContext dbContext) : EfRepository<CustomerPriceEntity, Guid>(dbContext), ICustomerPriceRepository
{
    public async Task<IReadOnlyList<CustomerPriceEntity>> GetByCustomerAndProductAsync(
        Guid customerId, Guid productId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerPrices
            .Where(c => c.CustomerId == customerId && c.ProductId == productId)
            .ToListAsync(cancellationToken);

}
