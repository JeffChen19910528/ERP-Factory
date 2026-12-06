using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Tax.Application.TaxProfiles.Dtos;
using ERP.Modules.Tax.Application.TaxProfiles.Queries.SearchTaxProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.ReadStores;

public sealed class TaxProfileSearchReadStore(TaxDbContext dbContext) : ITaxProfileSearchReadStore
{
    public async Task<PagedResult<TaxProfileDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TaxProfiles.AsNoTracking().Where(t => t.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(t => t.Code.Contains(keyword) || t.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(t => t.Code) : query.OrderBy(t => t.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt),
            _ => query.OrderBy(t => t.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var profiles = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = profiles.Select(t => new TaxProfileDto(
            t.Id, t.Code, t.Name, t.Type.ToString(), t.Status.ToString(),
            t.Rates.OrderByDescending(r => r.EffectiveDate).Select(r => new TaxRateDto(r.Id, r.Rate, r.EffectiveDate, r.ExpiryDate)).ToArray()
        )).ToList();

        return new PagedResult<TaxProfileDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
