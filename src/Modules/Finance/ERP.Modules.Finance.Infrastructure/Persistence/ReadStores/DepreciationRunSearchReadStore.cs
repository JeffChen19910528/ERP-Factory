using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Mapping;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationRuns;
using Microsoft.EntityFrameworkCore;
using DepreciationRunStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class DepreciationRunSearchReadStore(FinanceDbContext dbContext) : IDepreciationRunSearchReadStore
{
    public async Task<PagedResult<DepreciationRunDto>> SearchAsync(SearchDepreciationRunsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var runs = dbContext.DepreciationRuns.AsNoTracking().Include(r => r.Lines).Where(r => r.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            runs = runs.Where(r => r.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<DepreciationRunStatus>(query.Status, true, out var status))
        {
            runs = runs.Where(r => r.Status == status);
        }

        var totalCount = await runs.CountAsync(cancellationToken);
        var page = await runs
            .OrderByDescending(r => r.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DepreciationRunDto>(page.Select(r => r.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
