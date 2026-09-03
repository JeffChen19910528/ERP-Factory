namespace ERP.Modules.Finance.Domain.FixedAssets;

public interface IAssetCategoryRepository
{
    Task<AssetCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string categoryCode, Guid? excludeCategoryId = null, CancellationToken cancellationToken = default);

    void Add(AssetCategory category);

    void Update(AssetCategory category);
}
