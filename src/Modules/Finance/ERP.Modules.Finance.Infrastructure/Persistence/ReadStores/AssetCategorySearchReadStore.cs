using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Mapping;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchAssetCategories;
using Microsoft.EntityFrameworkCore;
using AssetCategoryStatus = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategoryStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class AssetCategorySearchReadStore(FinanceDbContext dbContext) : IAssetCategorySearchReadStore
{
    public async Task<PagedResult<AssetCategoryDto>> SearchAsync(SearchAssetCategoriesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var categories = dbContext.AssetCategories.AsNoTracking().Where(c => c.CompanyId == query.CompanyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<AssetCategoryStatus>(query.Status, true, out var status))
        {
            categories = categories.Where(c => c.Status == status);
        }

        var totalCount = await categories.CountAsync(cancellationToken);
        var page = await categories
            .OrderByDescending(c => c.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AssetCategoryDto>(page.Select(c => c.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
