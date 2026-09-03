using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class AssetCategoryRepository(FinanceDbContext dbContext)
    : EfRepository<AssetCategoryAggregate, Guid>(dbContext), IAssetCategoryRepository
{
    public async Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string categoryCode, Guid? excludeCategoryId = null, CancellationToken cancellationToken = default) =>
        await dbContext.AssetCategories.AnyAsync(
            c => c.CompanyId == companyId && c.CategoryCode == categoryCode && (excludeCategoryId == null || c.Id != excludeCategoryId),
            cancellationToken);
}
