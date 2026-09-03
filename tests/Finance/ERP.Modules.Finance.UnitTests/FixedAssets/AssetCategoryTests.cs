using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.FixedAssets;

public class AssetCategoryTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid AssetAccountId = Guid.NewGuid();
    private static readonly Guid AccumulatedDepreciationAccountId = Guid.NewGuid();
    private static readonly Guid DepreciationExpenseAccountId = Guid.NewGuid();

    private static AssetCategory CreateCategory(string code = "CAT-001") =>
        AssetCategory.Create(
            TenantId, CompanyId, code, "Office Equipment", AssetClass.FurnitureAndFixture, AssetAccountId,
            AccumulatedDepreciationAccountId, DepreciationExpenseAccountId, 60, ActorId);

    [Fact]
    public void Create_Should_Throw_When_CategoryCodeMissing()
    {
        var act = () => AssetCategory.Create(
            TenantId, CompanyId, " ", "Office Equipment", AssetClass.FurnitureAndFixture, AssetAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_CategoryNameMissing()
    {
        var act = () => AssetCategory.Create(
            TenantId, CompanyId, "CAT-001", " ", AssetClass.FurnitureAndFixture, AssetAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_NAME_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AssetAccountIdEmpty()
    {
        var act = () => AssetCategory.Create(
            TenantId, CompanyId, "CAT-001", "Office Equipment", AssetClass.FurnitureAndFixture, Guid.Empty, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_ASSET_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_DefaultUsefulLifeMonthsNotPositive()
    {
        var act = () => AssetCategory.Create(
            TenantId, CompanyId, "CAT-001", "Office Equipment", AssetClass.FurnitureAndFixture, AssetAccountId, null, null, 0, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_USEFUL_LIFE_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_And_NormalizeCode()
    {
        var category = CreateCategory("  cat-001  ");

        category.CategoryCode.Should().Be("CAT-001");
        category.CategoryName.Should().Be("Office Equipment");
        category.Status.Should().Be(AssetCategoryStatus.Active);
        category.AssetAccountId.Should().Be(AssetAccountId);
        category.AccumulatedDepreciationAccountId.Should().Be(AccumulatedDepreciationAccountId);
        category.DepreciationExpenseAccountId.Should().Be(DepreciationExpenseAccountId);
        category.DefaultUsefulLifeMonths.Should().Be(60);
    }

    [Fact]
    public void Update_Should_Throw_When_CategoryNameMissing()
    {
        var category = CreateCategory();

        var act = () => category.Update(" ", AssetClass.Vehicle, AssetAccountId, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_NAME_REQUIRED");
    }

    [Fact]
    public void Update_Should_Throw_When_AssetAccountIdEmpty()
    {
        var category = CreateCategory();

        var act = () => category.Update("Renamed", AssetClass.Vehicle, Guid.Empty, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_ASSET_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Update_Should_Throw_When_DefaultUsefulLifeMonthsNotPositive()
    {
        var category = CreateCategory();

        var act = () => category.Update("Renamed", AssetClass.Vehicle, AssetAccountId, null, null, -1, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_USEFUL_LIFE_INVALID");
    }

    [Fact]
    public void Update_Should_Succeed_And_LeaveCategoryCodeUnchanged()
    {
        var category = CreateCategory();
        var newAssetAccountId = Guid.NewGuid();

        category.Update("Renamed Equipment", AssetClass.Machinery, newAssetAccountId, null, null, 36, ActorId);

        category.CategoryCode.Should().Be("CAT-001");
        category.CategoryName.Should().Be("Renamed Equipment");
        category.AssetClass.Should().Be(AssetClass.Machinery);
        category.AssetAccountId.Should().Be(newAssetAccountId);
        category.DefaultUsefulLifeMonths.Should().Be(36);
    }

    [Fact]
    public void Deactivate_Should_TransitionToInactive()
    {
        var category = CreateCategory();

        category.Deactivate(ActorId);

        category.Status.Should().Be(AssetCategoryStatus.Inactive);
    }

    [Fact]
    public void Deactivate_Should_Throw_When_AlreadyInactive()
    {
        var category = CreateCategory();
        category.Deactivate(ActorId);

        var act = () => category.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_INVALID_TRANSITION");
    }

    [Fact]
    public void Activate_Should_TransitionToActive()
    {
        var category = CreateCategory();
        category.Deactivate(ActorId);

        category.Activate(ActorId);

        category.Status.Should().Be(AssetCategoryStatus.Active);
    }

    [Fact]
    public void Activate_Should_Throw_When_AlreadyActive()
    {
        var category = CreateCategory();

        var act = () => category.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ASSET_CATEGORY_INVALID_TRANSITION");
    }
}
