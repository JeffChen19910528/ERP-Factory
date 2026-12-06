using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Mapping;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationSchedules;
using Microsoft.EntityFrameworkCore;
using DepreciationScheduleStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationScheduleStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class DepreciationScheduleSearchReadStore(FinanceDbContext dbContext) : IDepreciationScheduleSearchReadStore
{
    public async Task<PagedResult<DepreciationScheduleDto>> SearchAsync(SearchDepreciationSchedulesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var schedules = dbContext.DepreciationSchedules.AsNoTracking().Include(s => s.Periods).Where(s => s.CompanyId == query.CompanyId).AsQueryable();

        if (query.FixedAssetId.HasValue)
        {
            schedules = schedules.Where(s => s.FixedAssetId == query.FixedAssetId.Value);
        }

        if (query.AssetCategoryId.HasValue)
        {
            schedules = schedules.Where(s => s.AssetCategoryId == query.AssetCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<DepreciationScheduleStatus>(query.Status, true, out var status))
        {
            schedules = schedules.Where(s => s.Status == status);
        }

        var totalCount = await schedules.CountAsync(cancellationToken);
        var page = await schedules
            .OrderByDescending(s => s.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DepreciationScheduleDto>(page.Select(s => s.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
