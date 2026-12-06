using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Mapping;
using ERP.Modules.Finance.Application.Closing.Queries.SearchYearEndClosings;
using Microsoft.EntityFrameworkCore;
using ClosingStatus = global::ERP.Modules.Finance.Domain.Closing.ClosingStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class YearEndClosingSearchReadStore(FinanceDbContext dbContext) : IYearEndClosingSearchReadStore
{
    public async Task<PagedResult<YearEndClosingDto>> SearchAsync(SearchYearEndClosingsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var items = dbContext.YearEndClosings.AsNoTracking().Where(y => y.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalYearId.HasValue)
        {
            items = items.Where(y => y.FiscalYearId == query.FiscalYearId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<ClosingStatus>(query.Status, true, out var status))
        {
            items = items.Where(y => y.Status == status);
        }

        var totalCount = await items.CountAsync(cancellationToken);
        var page = await items
            .OrderByDescending(y => y.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<YearEndClosingDto>(page.Select(y => y.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
