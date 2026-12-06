using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Currency.Application.Currencies.Dtos;
using ERP.Modules.Currency.Application.Currencies.Queries.SearchCurrencies;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Currency.Infrastructure.Persistence.ReadStores;

public sealed class CurrencySearchReadStore(CurrencyDbContext dbContext) : ICurrencySearchReadStore
{
    public async Task<PagedResult<CurrencyDto>> SearchAsync(
        Guid tenantId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Currencies.AsNoTracking().Where(c => c.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(c => c.Code.Contains(keyword) || c.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(c => c.Code) : query.OrderBy(c => c.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => query.OrderBy(c => c.Code)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var currencies = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = currencies.Select(c => new CurrencyDto(
            c.Id, c.Code, c.Name, c.Symbol, c.DecimalPlaces, c.Status.ToString(),
            c.ExchangeRates.OrderByDescending(r => r.EffectiveDate).Select(r => new CurrencyExchangeRateDto(r.Id, r.EffectiveDate, r.Rate)).ToArray()
        )).ToList();

        return new PagedResult<CurrencyDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
