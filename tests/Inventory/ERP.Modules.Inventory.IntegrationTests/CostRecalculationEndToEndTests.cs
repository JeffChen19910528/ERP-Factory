using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Costing.Commands.CreateCostAdjustment;
using ERP.Modules.Inventory.Application.Costing.Commands.CreateCostingPolicy;
using ERP.Modules.Inventory.Application.Costing.Commands.RecalculateCost;
using ERP.Modules.Inventory.Application.Costing.Commands.UpdateStandardCost;
using ERP.Modules.Inventory.Application.Costing.Queries.GetCostLayers;
using ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValuation;
using ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValueHistory;
using ERP.Modules.Inventory.Application.Costing.Queries.SearchCostAdjustments;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsIssue;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using ICostAdjustmentRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostAdjustmentRepository;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using ICostLayerRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostLayerRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Inventory Costing pipeline: seed real InventoryTransaction rows (carrying
/// UnitCost) via PostGoodsReceiptCommandHandler/PostGoodsIssueCommandHandler, create a real CostingPolicy,
/// run RecalculateCostCommandHandler against the real database, and verify the persisted CostLayer rows and
/// CostingPolicy snapshot - then recalculate a second time and assert the persisted result is identical,
/// proving reproducibility survives the full persistence round-trip, not only the pure-function level already
/// covered by CostRecalculationServiceTests.
/// </summary>
public class CostRecalculationEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    private ICostingPolicyRepository PolicyRepo() => new CostingPolicyRepository(_dbFactory.Context);

    private ICostLayerRepository LayerRepo() => new CostLayerRepository(_dbFactory.Context);

    private ICostAdjustmentRepository AdjustmentRepo() => new CostAdjustmentRepository(_dbFactory.Context);

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    private static Mock<ICurrencyValidationService> ActiveCurrencyMock()
    {
        var mock = new Mock<ICurrencyValidationService>();
        mock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CurrencyValidationResult(true, true));
        return mock;
    }

    private async Task ReceiveAsync(decimal quantity, decimal unitCost, DateOnly date)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, CurrentUser());

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, null, null, null, date, "Purchase.GoodsReceipt", Guid.NewGuid(), null, null, unitCost),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private async Task IssueAsync(decimal quantity, DateOnly date)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var handler = new PostGoodsIssueCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, CurrentUser());

        await handler.Handle(
            new PostGoodsIssueCommand(ProductId, WarehouseId, quantity, null, date, "Sales.ShipmentLine", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private async Task<Guid> CreatePolicyAsync(CostingMethod method, decimal? standardCost = null, Guid? currencyId = null)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateCostingPolicyCommandHandler(
            PolicyRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object, ActiveCurrencyMock().Object, unitOfWork, CurrentUser());
        var id = await handler.Handle(new CreateCostingPolicyCommand(ProductId, WarehouseId, method, standardCost, currencyId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    private async Task RecalculateAsync(Guid policyId)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new RecalculateCostCommandHandler(
            PolicyRepo(), LayerRepo(), new InventoryTransactionRepository(_dbFactory.Context), unitOfWork, CurrentUser());
        await handler.Handle(new RecalculateCostCommand(policyId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Recalculate_Fifo_Should_PersistSurvivingLayers_And_PolicySnapshot()
    {
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        await ReceiveAsync(10m, 8m, new DateOnly(2026, 1, 5));
        await IssueAsync(15m, new DateOnly(2026, 1, 10));
        var policyId = await CreatePolicyAsync(CostingMethod.Fifo);

        await RecalculateAsync(policyId);

        var policy = await PolicyRepo().GetByIdAsync(policyId);
        policy!.LastRecalculatedOnHandQuantity.Should().Be(5m);
        policy.LastRecalculatedTotalValue.Should().Be(40m);
        policy.LastRecalculatedAverageCost.Should().Be(8m);
        policy.LastRecalculatedAt.Should().NotBeNull();

        var layers = await LayerRepo().GetByProductWarehouseAsync(CompanyId, ProductId, WarehouseId);
        layers.Should().ContainSingle();
        layers[0].RemainingQuantity.Should().Be(5m);
        layers[0].UnitCost.Should().Be(8m);
    }

    [Fact]
    public async Task Recalculate_Should_BeIdempotent_When_RunTwice_AgainstUnchangedHistory()
    {
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        await ReceiveAsync(10m, 8m, new DateOnly(2026, 1, 5));
        await IssueAsync(15m, new DateOnly(2026, 1, 10));
        var policyId = await CreatePolicyAsync(CostingMethod.Fifo);

        await RecalculateAsync(policyId);
        var firstPolicy = await PolicyRepo().GetByIdAsync(policyId);
        var firstLayers = await LayerRepo().GetByProductWarehouseAsync(CompanyId, ProductId, WarehouseId);

        await RecalculateAsync(policyId);
        var secondPolicy = await PolicyRepo().GetByIdAsync(policyId);
        var secondLayers = await LayerRepo().GetByProductWarehouseAsync(CompanyId, ProductId, WarehouseId);

        secondPolicy!.LastRecalculatedOnHandQuantity.Should().Be(firstPolicy!.LastRecalculatedOnHandQuantity);
        secondPolicy.LastRecalculatedTotalValue.Should().Be(firstPolicy.LastRecalculatedTotalValue);
        secondPolicy.LastRecalculatedAverageCost.Should().Be(firstPolicy.LastRecalculatedAverageCost);
        secondLayers.Should().HaveCount(firstLayers.Count);
        secondLayers[0].RemainingQuantity.Should().Be(firstLayers[0].RemainingQuantity);
        secondLayers[0].UnitCost.Should().Be(firstLayers[0].UnitCost);
    }

    [Fact]
    public async Task Recalculate_Average_Should_PersistMovingAverageSnapshot_WithNoLayers()
    {
        await ReceiveAsync(10m, 4m, new DateOnly(2026, 1, 1));
        await ReceiveAsync(10m, 6m, new DateOnly(2026, 1, 2));
        var policyId = await CreatePolicyAsync(CostingMethod.Average);

        await RecalculateAsync(policyId);

        var policy = await PolicyRepo().GetByIdAsync(policyId);
        policy!.LastRecalculatedOnHandQuantity.Should().Be(20m);
        policy.LastRecalculatedAverageCost.Should().Be(5m);
        policy.LastRecalculatedTotalValue.Should().Be(100m);

        (await LayerRepo().GetByProductWarehouseAsync(CompanyId, ProductId, WarehouseId)).Should().BeEmpty();
    }

    [Fact]
    public async Task Recalculate_Should_Throw_When_MethodIsStandard()
    {
        var policyId = await CreatePolicyAsync(CostingMethod.Standard, 10m);

        var act = () => RecalculateAsync(policyId);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("COSTING_POLICY_STANDARD_NOT_RECALCULABLE");
    }

    [Fact]
    public async Task GetInventoryValuation_Standard_Should_ComputeLive_FromOnHandQuantity()
    {
        await ReceiveAsync(10m, 999m, new DateOnly(2026, 1, 1));
        await CreatePolicyAsync(CostingMethod.Standard, 7m);

        var handler = new GetInventoryValuationQueryHandler(PolicyRepo(), new StockItemRepository(_dbFactory.Context), CurrentUser());
        var valuation = await handler.Handle(new GetInventoryValuationQuery(ProductId, WarehouseId), CancellationToken.None);

        valuation.OnHandQuantity.Should().Be(10m);
        valuation.AverageCost.Should().Be(7m);
        valuation.TotalValue.Should().Be(70m);
    }

    [Fact]
    public async Task GetInventoryValuation_Fifo_Should_ReadPolicySnapshot_NotLiveQuantity()
    {
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        var policyId = await CreatePolicyAsync(CostingMethod.Fifo);
        await RecalculateAsync(policyId);

        var handler = new GetInventoryValuationQueryHandler(PolicyRepo(), new StockItemRepository(_dbFactory.Context), CurrentUser());
        var valuation = await handler.Handle(new GetInventoryValuationQuery(ProductId, WarehouseId), CancellationToken.None);

        valuation.OnHandQuantity.Should().Be(10m);
        valuation.TotalValue.Should().Be(50m);
    }

    [Fact]
    public async Task GetInventoryValueHistory_Should_ReturnRunningSnapshotPerTransaction()
    {
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        await IssueAsync(4m, new DateOnly(2026, 1, 2));
        await CreatePolicyAsync(CostingMethod.Fifo);

        var handler = new GetInventoryValueHistoryQueryHandler(PolicyRepo(), new InventoryTransactionRepository(_dbFactory.Context), CurrentUser());
        var history = (await handler.Handle(new GetInventoryValueHistoryQuery(ProductId, WarehouseId), CancellationToken.None)).ToList();

        history.Should().HaveCount(2);
        history[0].RunningOnHandQuantity.Should().Be(10m);
        history[1].RunningOnHandQuantity.Should().Be(6m);
    }

    [Fact]
    public async Task UpdateStandardCost_Should_Throw_When_MethodIsNotStandard()
    {
        var policyId = await CreatePolicyAsync(CostingMethod.Fifo);
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new UpdateStandardCostCommandHandler(PolicyRepo(), unitOfWork, CurrentUser());

        var act = () => handler.Handle(new UpdateStandardCostCommand(policyId, 5m), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("COSTING_POLICY_NOT_STANDARD_METHOD");
    }

    [Fact]
    public async Task CreateCostAdjustment_Should_Persist_And_BeSearchable()
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var createHandler = new CreateCostAdjustmentCommandHandler(
            AdjustmentRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object, ActiveCurrencyMock().Object, unitOfWork, CurrentUser());

        await createHandler.Handle(
            new CreateCostAdjustmentCommand(ProductId, WarehouseId, -25m, "Physical damage write-down", DateTimeOffset.UtcNow), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var searchHandler = new SearchCostAdjustmentsQueryHandler(AdjustmentRepo(), CurrentUser());
        var results = await searchHandler.Handle(new SearchCostAdjustmentsQuery(ProductId, WarehouseId), CancellationToken.None);

        results.Should().ContainSingle(a => a.Amount == -25m && a.Reason == "Physical damage write-down");
    }

    [Fact]
    public async Task GetCostLayers_Should_ReturnEmpty_BeforeAnyRecalculation()
    {
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        await CreatePolicyAsync(CostingMethod.Fifo);

        var handler = new GetCostLayersQueryHandler(LayerRepo(), CurrentUser());
        var layers = await handler.Handle(new GetCostLayersQuery(ProductId, WarehouseId), CancellationToken.None);

        layers.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateCostingPolicy_Should_Throw_When_CurrencyDoesNotExist()
    {
        var inactiveCurrencyMock = new Mock<ICurrencyValidationService>();
        inactiveCurrencyMock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CurrencyValidationResult(false, false));
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateCostingPolicyCommandHandler(
            PolicyRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object, inactiveCurrencyMock.Object, unitOfWork, CurrentUser());

        var act = () => handler.Handle(new CreateCostingPolicyCommand(ProductId, WarehouseId, CostingMethod.Fifo, null, Guid.NewGuid()), CancellationToken.None);

        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("CURRENCY_NOT_FOUND");
    }

    [Fact]
    public async Task CreateCostAdjustment_Should_Throw_When_CurrencyDoesNotExist()
    {
        var inactiveCurrencyMock = new Mock<ICurrencyValidationService>();
        inactiveCurrencyMock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CurrencyValidationResult(false, false));
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateCostAdjustmentCommandHandler(
            AdjustmentRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object, inactiveCurrencyMock.Object, unitOfWork, CurrentUser());

        var act = () => handler.Handle(
            new CreateCostAdjustmentCommand(ProductId, WarehouseId, -25m, "Damage", DateTimeOffset.UtcNow, Guid.NewGuid()), CancellationToken.None);

        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("CURRENCY_NOT_FOUND");
    }

    [Fact]
    public async Task Recalculate_Should_PropagatePolicyCurrencyId_OntoNewCostLayers()
    {
        var currencyId = Guid.NewGuid();
        await ReceiveAsync(10m, 5m, new DateOnly(2026, 1, 1));
        var policyId = await CreatePolicyAsync(CostingMethod.Fifo, currencyId: currencyId);

        await RecalculateAsync(policyId);

        var layers = await LayerRepo().GetByProductWarehouseAsync(CompanyId, ProductId, WarehouseId);
        layers.Should().ContainSingle(l => l.CurrencyId == currencyId);
    }

    [Fact]
    public async Task CreateCostAdjustment_Should_PersistCurrencyId()
    {
        var currencyId = Guid.NewGuid();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var createHandler = new CreateCostAdjustmentCommandHandler(
            AdjustmentRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object, ActiveCurrencyMock().Object, unitOfWork, CurrentUser());

        await createHandler.Handle(
            new CreateCostAdjustmentCommand(ProductId, WarehouseId, -25m, "Currency-aware adjustment", DateTimeOffset.UtcNow, currencyId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var searchHandler = new SearchCostAdjustmentsQueryHandler(AdjustmentRepo(), CurrentUser());
        var results = await searchHandler.Handle(new SearchCostAdjustmentsQuery(ProductId, WarehouseId), CancellationToken.None);

        results.Should().ContainSingle(a => a.CurrencyId == currencyId);
    }

    public void Dispose() => _dbFactory.Dispose();
}
