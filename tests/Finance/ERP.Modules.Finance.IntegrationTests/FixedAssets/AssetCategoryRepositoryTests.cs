using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

public class AssetCategoryRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly AssetCategoryRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid AssetAccountId = Guid.NewGuid();

    public AssetCategoryRepositoryTests() => _repository = new AssetCategoryRepository(_factory.Context);

    private static AssetCategory CreateCategory(string code = "CAT-001") =>
        AssetCategory.Create(TenantId, CompanyId, code, "Office Equipment", AssetClass.FurnitureAndFixture, AssetAccountId, null, null, 60, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var category = CreateCategory();
        _repository.Add(category);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(category.Id);

        loaded.Should().NotBeNull();
        loaded!.CategoryCode.Should().Be("CAT-001");
        loaded.CategoryName.Should().Be("Office Equipment");
        loaded.AssetClass.Should().Be(AssetClass.FurnitureAndFixture);
        loaded.AssetAccountId.Should().Be(AssetAccountId);
        loaded.DefaultUsefulLifeMonths.Should().Be(60);
        loaded.Status.Should().Be(AssetCategoryStatus.Active);
    }

    [Fact]
    public async Task ExistsWithCodeInCompanyAsync_Should_DetectDuplicates()
    {
        var category = CreateCategory("CAT-DUP");
        _repository.Add(category);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CAT-DUP")).Should().BeTrue();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CAT-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CAT-DUP", category.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ExistsWithCodeInCompanyAsync_Should_BeScopedToCompany()
    {
        var category = CreateCategory("CAT-SCOPED");
        _repository.Add(category);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithCodeInCompanyAsync(Guid.NewGuid(), "CAT-SCOPED")).Should().BeFalse();
    }

    [Fact]
    public async Task Update_Should_PersistStatusChange()
    {
        var category = CreateCategory();
        _repository.Add(category);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(category.Id);
        loaded!.Deactivate(ActorId);
        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(category.Id);
        reloaded!.Status.Should().Be(AssetCategoryStatus.Inactive);
    }

    public void Dispose() => _factory.Dispose();
}
