using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.PriceList.Application.PriceLists.Dtos;
using ERP.Modules.PriceList.Application.PriceLists.Queries.SearchPriceLists;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PriceList.Infrastructure.Persistence.ReadStores;

public sealed class PriceListSearchReadStore(PriceListDbContext dbContext) : IPriceListSearchReadStore
{
    public async Task<PagedResult<PriceListDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.PriceLists.AsNoTracking().Where(p => p.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(p => p.Code.Contains(keyword) || p.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var priceLists = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = priceLists.Select(p => new PriceListDto(
            p.Id, p.Code, p.Name, p.Type.ToString(), p.CurrencyId, p.Status.ToString(), p.EffectiveFrom, p.EffectiveTo,
            p.Items.Select(i => new PriceListItemDto(i.Id, i.ProductId, i.UnitPrice, i.MinQuantity)).ToArray()
        )).ToList();

        return new PagedResult<PriceListDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
