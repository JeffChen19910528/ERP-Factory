using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;

namespace ERP.Modules.Finance.Application.FixedAssets.Mapping;

public static class AssetCategoryMapping
{
    public static AssetCategoryDto ToDto(this AssetCategoryAggregate category) =>
        new(
            category.Id, category.CategoryCode, category.CategoryName, category.AssetClass.ToString(), category.AssetAccountId,
            category.AccumulatedDepreciationAccountId, category.DepreciationExpenseAccountId, category.DefaultUsefulLifeMonths,
            category.Status.ToString());
}
