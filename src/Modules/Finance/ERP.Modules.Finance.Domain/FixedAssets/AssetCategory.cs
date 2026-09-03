using ERP.Modules.Finance.Domain.FixedAssets.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>
/// Aggregate Root. Company-owned, flat classification master data - this sprint's structural equivalent of
/// Account, not a rebuild of Chart of Accounts itself (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Domain Model). CategoryCode is unique per Company (enforced by the Application
/// layer) and immutable after Create. AssetAccountId/AccumulatedDepreciationAccountId/
/// DepreciationExpenseAccountId existence/IsPostingAllowed/Active/AccountGroup validation against the
/// same-module Account aggregate is entirely the Application layer's own responsibility - this Domain layer
/// never touches IAccountRepository. DefaultUsefulLifeMonths/AccumulatedDepreciationAccountId/
/// DepreciationExpenseAccountId are declared-only extension points for a future, not-yet-built Depreciation
/// sprint - nothing in this sprint reads them.
/// </summary>
public sealed class AssetCategory : CompanyOwnedAggregateRoot<Guid>
{
    public string CategoryCode { get; private set; } = null!;

    public string CategoryName { get; private set; } = null!;

    public AssetClass AssetClass { get; private set; }

    public Guid AssetAccountId { get; private set; }

    public Guid? AccumulatedDepreciationAccountId { get; private set; }

    public Guid? DepreciationExpenseAccountId { get; private set; }

    public int? DefaultUsefulLifeMonths { get; private set; }

    public AssetCategoryStatus Status { get; private set; }

    private AssetCategory()
    {
    }

    private AssetCategory(
        Guid id, Guid tenantId, Guid companyId, string categoryCode, string categoryName, AssetClass assetClass, Guid assetAccountId,
        Guid? accumulatedDepreciationAccountId, Guid? depreciationExpenseAccountId, int? defaultUsefulLifeMonths, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        CategoryCode = categoryCode;
        CategoryName = categoryName;
        AssetClass = assetClass;
        AssetAccountId = assetAccountId;
        AccumulatedDepreciationAccountId = accumulatedDepreciationAccountId;
        DepreciationExpenseAccountId = depreciationExpenseAccountId;
        DefaultUsefulLifeMonths = defaultUsefulLifeMonths;
        Status = AssetCategoryStatus.Active;
        MarkCreated(createdBy);
    }

    public static AssetCategory Create(
        Guid tenantId, Guid companyId, string categoryCode, string categoryName, AssetClass assetClass, Guid assetAccountId,
        Guid? accumulatedDepreciationAccountId, Guid? depreciationExpenseAccountId, int? defaultUsefulLifeMonths, Guid createdBy)
    {
        RequireField(categoryCode, "ASSET_CATEGORY_CODE_REQUIRED", "A Category Code is required.");
        RequireField(categoryName, "ASSET_CATEGORY_NAME_REQUIRED", "A Category Name is required.");

        if (assetAccountId == Guid.Empty)
        {
            throw new DomainException("ASSET_CATEGORY_ASSET_ACCOUNT_REQUIRED", "An Asset Account is required.");
        }

        if (defaultUsefulLifeMonths is < 1)
        {
            throw new DomainException("ASSET_CATEGORY_USEFUL_LIFE_INVALID", "Default Useful Life Months must be positive when supplied.");
        }

        var category = new AssetCategory(
            Guid.NewGuid(), tenantId, companyId, categoryCode.Trim().ToUpperInvariant(), categoryName.Trim(), assetClass, assetAccountId,
            accumulatedDepreciationAccountId, depreciationExpenseAccountId, defaultUsefulLifeMonths, createdBy);

        category.RaiseDomainEvent(new AssetCategoryCreated(category.Id, tenantId, companyId, category.CategoryCode, assetAccountId));

        return category;
    }

    /// <summary>CategoryName/AssetClass/accounts/DefaultUsefulLifeMonths only - CategoryCode is immutable
    /// after Create.</summary>
    public void Update(
        string categoryName, AssetClass assetClass, Guid assetAccountId, Guid? accumulatedDepreciationAccountId,
        Guid? depreciationExpenseAccountId, int? defaultUsefulLifeMonths, Guid actorId)
    {
        RequireField(categoryName, "ASSET_CATEGORY_NAME_REQUIRED", "A Category Name is required.");

        if (assetAccountId == Guid.Empty)
        {
            throw new DomainException("ASSET_CATEGORY_ASSET_ACCOUNT_REQUIRED", "An Asset Account is required.");
        }

        if (defaultUsefulLifeMonths is < 1)
        {
            throw new DomainException("ASSET_CATEGORY_USEFUL_LIFE_INVALID", "Default Useful Life Months must be positive when supplied.");
        }

        CategoryName = categoryName.Trim();
        AssetClass = assetClass;
        AssetAccountId = assetAccountId;
        AccumulatedDepreciationAccountId = accumulatedDepreciationAccountId;
        DepreciationExpenseAccountId = depreciationExpenseAccountId;
        DefaultUsefulLifeMonths = defaultUsefulLifeMonths;
        MarkUpdated(actorId);
        RaiseDomainEvent(new AssetCategoryUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status != AssetCategoryStatus.Inactive)
        {
            throw new BusinessRuleViolationException("ASSET_CATEGORY_INVALID_TRANSITION", "Only an Inactive Asset Category can be Activated.");
        }

        Status = AssetCategoryStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new AssetCategoryActivated(Id));
    }

    /// <summary>Deactivating an AssetCategory does not affect any FixedAsset already referencing it - Create
    /// for a new Asset against an Inactive Category is rejected by the Application layer
    /// (FIXED_ASSET_CATEGORY_INACTIVE, Edge Cases).</summary>
    public void Deactivate(Guid actorId)
    {
        if (Status != AssetCategoryStatus.Active)
        {
            throw new BusinessRuleViolationException("ASSET_CATEGORY_INVALID_TRANSITION", "Only an Active Asset Category can be Deactivated.");
        }

        Status = AssetCategoryStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new AssetCategoryDeactivated(Id));
    }

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
