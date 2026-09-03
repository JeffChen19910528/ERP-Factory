namespace ERP.Modules.Finance.Application.FixedAssets.Dtos;

public sealed record AssetCategoryDto(
    Guid Id, string CategoryCode, string CategoryName, string AssetClass, Guid AssetAccountId, Guid? AccumulatedDepreciationAccountId,
    Guid? DepreciationExpenseAccountId, int? DefaultUsefulLifeMonths, string Status);
