using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

public class FixedAssetRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly FixedAssetRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid OffsetAccountId = Guid.NewGuid();
    private static readonly Guid GainLossAccountId = Guid.NewGuid();
    private static readonly DateOnly AcquisitionDate = new(2026, 1, 15);
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    public FixedAssetRepositoryTests() => _repository = new FixedAssetRepository(_factory.Context);

    private static FixedAsset CreateDraft(string assetNumber = "FA-2026-0001") =>
        FixedAsset.Create(TenantId, CompanyId, assetNumber, "Forklift", AssetCategoryId, null, "Warehouse A", null, "John Doe", null, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var asset = CreateDraft();
        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(asset.Id);

        loaded.Should().NotBeNull();
        loaded!.AssetNumber.Should().Be("FA-2026-0001");
        loaded.AssetName.Should().Be("Forklift");
        loaded.Status.Should().Be(FixedAssetStatus.Draft);
    }

    [Fact]
    public async Task RoundTrip_Should_IncludeAllThreeOwnedHistoryCollections()
    {
        var asset = CreateDraft();
        asset.Acquire(AcquisitionDate, 10_000m, null, null, CurrencyId, ActorId);
        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);
        asset.Capitalize(Guid.NewGuid(), ActorId);
        asset.Transfer("Warehouse B", null, "Jane Doe", "relocation", ActorId);
        asset.Revalue(12_000m, "market adjustment", "Appraiser Co.", ActorId);

        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(asset.Id);

        loaded.Should().NotBeNull();
        loaded!.StatusHistory.Should().HaveCount(2);
        loaded.StatusHistory.Should().Contain(h => h.FromStatus == FixedAssetStatus.Draft && h.ToStatus == FixedAssetStatus.Acquired);
        loaded.StatusHistory.Should().Contain(h => h.FromStatus == FixedAssetStatus.Acquired && h.ToStatus == FixedAssetStatus.InService);

        loaded.TransferHistory.Should().ContainSingle();
        var transfer = loaded.TransferHistory.Single();
        transfer.FromLocation.Should().Be("Warehouse A");
        transfer.ToLocation.Should().Be("Warehouse B");

        loaded.ValuationHistory.Should().ContainSingle();
        var valuation = loaded.ValuationHistory.Single();
        valuation.PreviousValue.Should().Be(10_000m);
        valuation.NewValue.Should().Be(12_000m);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAsset()
    {
        var asset = CreateDraft();
        asset.Acquire(AcquisitionDate, 10_000m, null, null, CurrencyId, ActorId);
        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);
        var workflowInstanceId = Guid.NewGuid();
        asset.AttachWorkflowInstance(workflowInstanceId, ActorId);

        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(asset.Id);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnNull_When_NotFound()
    {
        var loaded = await _repository.GetByWorkflowInstanceIdAsync(Guid.NewGuid());

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_DetectDuplicates()
    {
        var asset = CreateDraft("FA-2026-DUP");
        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "FA-2026-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "FA-2026-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "FA-2026-DUP", asset.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_BeScopedToCompany()
    {
        var asset = CreateDraft("FA-2026-SCOPED");
        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(Guid.NewGuid(), "FA-2026-SCOPED")).Should().BeFalse();
    }

    [Fact]
    public async Task Update_Should_PersistTransferAndStatusChanges()
    {
        var asset = CreateDraft();
        _repository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(asset.Id);
        loaded!.Acquire(AcquisitionDate, 5_000m, null, null, CurrencyId, ActorId);
        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(asset.Id);
        reloaded!.Status.Should().Be(FixedAssetStatus.Acquired);
        reloaded.AcquisitionCost.Should().Be(5_000m);
        reloaded.StatusHistory.Should().ContainSingle();
    }

    public void Dispose() => _factory.Dispose();
}
