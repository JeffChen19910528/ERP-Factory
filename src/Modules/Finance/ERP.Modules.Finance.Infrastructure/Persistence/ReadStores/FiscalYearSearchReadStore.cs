using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FiscalYears.Dtos;
using ERP.Modules.Finance.Application.FiscalYears.Mapping;
using ERP.Modules.Finance.Application.FiscalYears.Queries.SearchFiscalYears;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class FiscalYearSearchReadStore(FinanceDbContext dbContext) : IFiscalYearSearchReadStore
{
    public async Task<PagedResult<FiscalYearDto>> SearchAsync(SearchFiscalYearsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var years = dbContext.FiscalYears.AsNoTracking().Include(y => y.Periods).Where(y => y.CompanyId == query.CompanyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            years = years.Where(y => y.Code.Contains(keyword));
        }

        var totalCount = await years.LongCountAsync(cancellationToken);

        // SQLite (this platform's integration-test provider) cannot translate ORDER BY over a
        // DateTimeOffset column, so the default sort is applied client-side, mirroring AccountSearchReadStore.
        var materialized = await years.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(y => y.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(y => y.ToDto()).ToList();

        return new PagedResult<FiscalYearDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
