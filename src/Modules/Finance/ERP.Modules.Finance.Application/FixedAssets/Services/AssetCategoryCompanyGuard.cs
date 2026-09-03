using ERP.SharedKernel.Exceptions;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;

namespace ERP.Modules.Finance.Application.FixedAssets.Services;

public static class AssetCategoryCompanyGuard
{
    public static void EnsureBelongsToCompany(this AssetCategoryAggregate category, Guid companyId)
    {
        if (category.CompanyId != companyId)
        {
            throw new EntityNotFoundException("AssetCategory", category.Id);
        }
    }
}
