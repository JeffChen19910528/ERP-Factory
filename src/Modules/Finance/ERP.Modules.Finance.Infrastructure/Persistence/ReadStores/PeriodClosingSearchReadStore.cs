using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Mapping;
using ERP.Modules.Finance.Application.Closing.Queries.SearchPeriodClosings;
using Microsoft.EntityFrameworkCore;
using ClosingStatus = global::ERP.Modules.Finance.Domain.Closing.ClosingStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class PeriodClosingSearchReadStore(FinanceDbContext dbContext) : IPeriodClosingSearchReadStore
{
    public async Task<PagedResult<PeriodClosingDto>> SearchAsync(SearchPeriodClosingsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var items = dbContext.PeriodClosings.AsNoTracking().Include(p => p.Checklist).Where(p => p.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            items = items.Where(p => p.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<ClosingStatus>(query.Status, true, out var status))
        {
            items = items.Where(p => p.Status == status);
        }

        var totalCount = await items.CountAsync(cancellationToken);
        var page = await items
            .OrderByDescending(p => p.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PeriodClosingDto>(page.Select(p => p.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
