using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AddAdditionalCost;
using ERP.Modules.Finance.Application.FixedAssets.Commands.RevalueFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetDisposal;
using ERP.Modules.Finance.Application.FixedAssets.Commands.TransferFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.UpdateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetAssetCategoryById;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetById;
using ERP.Modules.Finance.Application.FixedAssets.Queries.GetFixedAssetHistory;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

/// <summary>
/// Cross-company isolation for AssetCategory/FixedAsset - mirrors BudgetCompanyGuardTests exactly: every
/// handler with a caller-suppliable id (AssetId, AssetCategoryId) is exercised for real against a Company B
/// user context and must reject with EntityNotFoundException, never leaking existence information
/// (docs/specifications/usecases/finance/FixedAssetManagement.md, Business Rule 11).
/// </summary>
public class FixedAssetCompanyGuardTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly FixedAssetRepository _assetRepository;
    private readonly AssetCategoryRepository _categoryRepository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyA = Guid.NewGuid();
    private static readonly Guid CompanyB = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly Guid AssetAccountId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid OffsetAccountId = Guid.NewGuid();
    private static readonly Guid GainLossAccountId = Guid.NewGuid();
    private static readonly DateOnly AcquisitionDate = new(2026, 1, 15);
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private readonly ICurrentUserContext _companyBUser = new FakeCurrentUserContext(TenantId, CompanyB, ActorId, "Bob");
    private readonly IUnitOfWork _unitOfWork;

    public FixedAssetCompanyGuardTests()
    {
        _assetRepository = new FixedAssetRepository(_factory.Context);
        _categoryRepository = new AssetCategoryRepository(_factory.Context);
        _unitOfWork = new FinanceUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
    }

    private static FixedAsset CompanyAAsset() =>
        FixedAsset.Create(TenantId, CompanyA, "FA-2026-0001", "Forklift", AssetCategoryId, null, "Warehouse A", null, "John Doe", null, ActorId);

    private static AssetCategory CompanyACategory() =>
        AssetCategory.Create(TenantId, CompanyA, "CAT-001", "Office Equipment", AssetClass.FurnitureAndFixture, AssetAccountId, null, null, null, ActorId);

    private async Task<Guid> SeedCompanyAAssetAsync()
    {
        var asset = CompanyAAsset();
        _assetRepository.Add(asset);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return asset.Id;
    }

    private async Task<Guid> SeedCompanyACategoryAsync()
    {
        var category = CompanyACategory();
        _categoryRepository.Add(category);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return category.Id;
    }

    [Fact]
    public void FixedAsset_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var asset = CompanyAAsset();

        var act = () => asset.EnsureBelongsToCompany(CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void FixedAsset_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var asset = CompanyAAsset();

        var act = () => asset.EnsureBelongsToCompany(CompanyA);

        act.Should().NotThrow();
    }

    [Fact]
    public void AssetCategory_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var category = CompanyACategory();

        var act = () => category.EnsureBelongsToCompany(CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetFixedAssetById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new GetFixedAssetByIdQueryHandler(_assetRepository, _companyBUser);

        var act = () => handler.Handle(new GetFixedAssetByIdQuery(assetId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetFixedAssetHistory_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new GetFixedAssetHistoryQueryHandler(_assetRepository, _companyBUser);

        var act = () => handler.Handle(new GetFixedAssetHistoryQuery(assetId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetAssetCategoryById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var categoryId = await SeedCompanyACategoryAsync();
        var handler = new GetAssetCategoryByIdQueryHandler(_categoryRepository, _companyBUser);

        var act = () => handler.Handle(new GetAssetCategoryByIdQuery(categoryId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Update_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new UpdateFixedAssetCommandHandler(_assetRepository, Mock.Of<IDepartmentValidationService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new UpdateFixedAssetCommand(assetId, "Renamed", null, null, null, null, null), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Acquire_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new AcquireFixedAssetCommandHandler(
            _assetRepository, Mock.Of<ISupplierValidationService>(), Mock.Of<ICurrencyValidationService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new AcquireFixedAssetCommand(assetId, AcquisitionDate, 10_000m, null, null, CurrencyId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AddAdditionalCost_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new AddAdditionalCostCommandHandler(_assetRepository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new AddAdditionalCostCommand(assetId, 100m), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Transfer_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new TransferFixedAssetCommandHandler(_assetRepository, Mock.Of<IDepartmentValidationService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new TransferFixedAssetCommand(assetId, "Warehouse B", null, "Jane Doe", "reason"), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Revalue_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new RevalueFixedAssetCommandHandler(_assetRepository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new RevalueFixedAssetCommand(assetId, 5_000m, "reason", "Appraiser"), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SubmitForCapitalization_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new SubmitFixedAssetCapitalizationCommandHandler(
            _assetRepository, Mock.Of<IFiscalYearRepository>(), Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new SubmitFixedAssetCapitalizationCommand(assetId, FiscalPeriodId, PostingDate, OffsetAccountId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SubmitForDisposal_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var assetId = await SeedCompanyAAssetAsync();
        var handler = new SubmitFixedAssetDisposalCommandHandler(
            _assetRepository, Mock.Of<IFiscalYearRepository>(), Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new SubmitFixedAssetDisposalCommand(
                assetId, DisposalKind.Sale, 1_000m, "reason", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId),
            CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _factory.Dispose();
}
