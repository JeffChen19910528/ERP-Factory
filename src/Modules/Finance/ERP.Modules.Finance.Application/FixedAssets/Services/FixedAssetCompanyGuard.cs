using ERP.SharedKernel.Exceptions;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;

namespace ERP.Modules.Finance.Application.FixedAssets.Services;

public static class FixedAssetCompanyGuard
{
    public static void EnsureBelongsToCompany(this FixedAssetAggregate asset, Guid companyId)
    {
        if (asset.CompanyId != companyId)
        {
            throw new EntityNotFoundException("FixedAsset", asset.Id);
        }
    }
}
