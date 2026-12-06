using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Mapping;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.SearchRevaluationRuns;
using Microsoft.EntityFrameworkCore;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using RevaluationRunStatus = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRunStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class RevaluationRunSearchReadStore(FinanceDbContext dbContext) : IRevaluationRunSearchReadStore
{
    public async Task<PagedResult<RevaluationRunDto>> SearchAsync(SearchRevaluationRunsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var runs = dbContext.RevaluationRuns.AsNoTracking().Include(r => r.Results).Where(r => r.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            runs = runs.Where(r => r.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<RevaluationRunStatus>(query.Status, true, out var status))
        {
            runs = runs.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.DifferenceType) && Enum.TryParse<ExchangeDifferenceType>(query.DifferenceType, true, out var differenceType))
        {
            runs = runs.Where(r => r.DifferenceType == differenceType);
        }

        var totalCount = await runs.CountAsync(cancellationToken);
        var page = await runs
            .OrderByDescending(r => r.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<RevaluationRunDto>(page.Select(r => r.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
