using AssetClass = global::ERP.Modules.Finance.Domain.FixedAssets.AssetClass;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateAssetCategoryRequest(
    string CategoryCode, string CategoryName, AssetClass AssetClass, Guid AssetAccountId, Guid? AccumulatedDepreciationAccountId,
    Guid? DepreciationExpenseAccountId, int? DefaultUsefulLifeMonths);

public sealed record UpdateAssetCategoryRequest(
    string CategoryName, AssetClass AssetClass, Guid AssetAccountId, Guid? AccumulatedDepreciationAccountId,
    Guid? DepreciationExpenseAccountId, int? DefaultUsefulLifeMonths);
