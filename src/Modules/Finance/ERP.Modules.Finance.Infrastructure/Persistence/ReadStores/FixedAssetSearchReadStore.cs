using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Mapping;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;
using Microsoft.EntityFrameworkCore;
using FixedAssetStatus = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAssetStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class FixedAssetSearchReadStore(FinanceDbContext dbContext) : IFixedAssetSearchReadStore
{
    public async Task<PagedResult<FixedAssetDto>> SearchAsync(SearchFixedAssetsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var assets = dbContext.FixedAssets.AsNoTracking().Where(a => a.CompanyId == query.CompanyId).AsQueryable();

        if (query.AssetCategoryId.HasValue)
        {
            assets = assets.Where(a => a.AssetCategoryId == query.AssetCategoryId.Value);
        }

        if (query.DepartmentId.HasValue)
        {
            assets = assets.Where(a => a.DepartmentId == query.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<FixedAssetStatus>(query.Status, true, out var status))
        {
            assets = assets.Where(a => a.Status == status);
        }

        var totalCount = await assets.CountAsync(cancellationToken);
        var page = await assets
            .OrderByDescending(a => a.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FixedAssetDto>(page.Select(a => a.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
