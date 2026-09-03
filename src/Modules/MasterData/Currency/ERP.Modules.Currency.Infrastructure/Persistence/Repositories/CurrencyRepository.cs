using Microsoft.EntityFrameworkCore;
using CurrencyEntity = global::ERP.Modules.Currency.Domain.Currencies.Currency;
using ICurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Currency.Infrastructure.Persistence.Repositories;

public sealed class CurrencyRepository(CurrencyDbContext dbContext) : EfRepository<CurrencyEntity, Guid>(dbContext), ICurrencyRepository
{
    public Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Currencies.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken);

}
