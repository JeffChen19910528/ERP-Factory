using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Mapping;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class TaxAccountMappingSearchReadStore(FinanceDbContext dbContext) : ITaxAccountMappingSearchReadStore
{
    public async Task<PagedResult<TaxAccountMappingDto>> SearchAsync(
        SearchTaxAccountMappingsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var mappings = dbContext.TaxAccountMappings.AsNoTracking().Where(m => m.CompanyId == query.CompanyId).AsQueryable();

        if (query.TaxProfileId.HasValue)
        {
            mappings = mappings.Where(m => m.TaxProfileId == query.TaxProfileId.Value);
        }

        if (query.IsActive.HasValue)
        {
            mappings = mappings.Where(m => m.IsActive == query.IsActive.Value);
        }

        var totalCount = await mappings.CountAsync(cancellationToken);
        var page = await mappings
            .OrderByDescending(m => m.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TaxAccountMappingDto>(page.Select(m => m.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
