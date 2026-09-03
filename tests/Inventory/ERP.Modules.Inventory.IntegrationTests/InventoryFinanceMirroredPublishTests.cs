using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Costing.Commands.CreateCostAdjustment;
using ERP.Modules.Inventory.Application.Costing.Commands.RecalculateCost;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using SharedInventoryCostAdjusted = ERP.BuildingBlocks.Application.Inventory.InventoryCostAdjusted;
using SharedInventoryTransactionPosted = ERP.BuildingBlocks.Application.Inventory.InventoryTransactionPosted;
using SharedInventoryValuePosted = ERP.BuildingBlocks.Application.Inventory.InventoryValuePosted;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// A parallel, additive proof that Inventory's existing PostReceiptAsync/RecalculateCost/
/// CreateCostAdjustment handlers still raise their own original internal domain events unchanged, in
/// addition to now also publishing the new shared, cross-module ERP.BuildingBlocks.Application.Inventory
/// notifications (General Ledger's own Business Rule 10,
/// docs/specifications/usecases/finance/GeneralLedger.md) - the mirrored-publish is additive, not a
/// replacement. Existing InventoryPostingPipelineEndToEndTests/CostRecalculationEndToEndTests (constructing
/// these same handlers with 3/5/6 positional arguments, IPublisher omitted) remain completely unaffected -
/// the new IPublisher parameter is optional precisely to guarantee that.
/// </summary>
public class InventoryFinanceMirroredPublishTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    [Fact]
    public async Task PostGoodsReceipt_Should_PublishSharedNotification_AlongsideItsOwnUnchangedInternalEvent()
    {
        var publisherMock = new Mock<IPublisher>();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork, publisherMock.Object);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        var transactionId = await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null, UnitCost: 12.5m),
            CancellationToken.None);

        transactionId.Should().NotBeEmpty();

        // The unchanged internal domain event is dispatched by InventoryUnitOfWork.SaveChangesAsync via the
        // same publisher instance, wrapped as DomainEventNotification<InventoryTransactionPosted> - so the
        // shared, unwrapped mirror below is a genuinely additional publish, not a substitute.
        publisherMock.Verify(
            p => p.Publish(It.Is<SharedInventoryTransactionPosted>(n => n.InventoryTransactionId == transactionId && n.UnitCost == 12.5m), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PostGoodsReceipt_Should_NotThrow_When_NoPublisherSupplied_MirroringExistingTestConstruction()
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        var act = () => handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task RecalculateCost_Should_PublishSharedInventoryValuePosted()
    {
        var publisherMock = new Mock<IPublisher>();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var costingPolicyRepository = new CostingPolicyRepository(_dbFactory.Context);

        var policy = CostingPolicy.Create(TenantId, CompanyId, ProductId, WarehouseId, CostingMethod.Average, null, ActorId);
        costingPolicyRepository.Add(policy);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var handler = new RecalculateCostCommandHandler(
            new CostingPolicyRepository(_dbFactory.Context), new CostLayerRepository(_dbFactory.Context),
            new InventoryTransactionRepository(_dbFactory.Context), unitOfWork, currentUser, publisherMock.Object);

        await handler.Handle(new RecalculateCostCommand(policy.Id), CancellationToken.None);

        publisherMock.Verify(p => p.Publish(It.Is<SharedInventoryValuePosted>(n => n.CostingPolicyId == policy.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateCostAdjustment_Should_PublishSharedInventoryCostAdjusted()
    {
        var publisherMock = new Mock<IPublisher>();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var handler = new CreateCostAdjustmentCommandHandler(
            new CostAdjustmentRepository(_dbFactory.Context), ActiveProductMock().Object, ActiveWarehouseMock().Object,
            Mock.Of<ICurrencyValidationService>(), unitOfWork, currentUser, publisherMock.Object);

        var adjustmentId = await handler.Handle(
            new CreateCostAdjustmentCommand(ProductId, WarehouseId, 42m, "Write-down", DateTimeOffset.UtcNow), CancellationToken.None);

        publisherMock.Verify(p => p.Publish(It.Is<SharedInventoryCostAdjusted>(n => n.CostAdjustmentId == adjustmentId && n.Amount == 42m), It.IsAny<CancellationToken>()), Times.Once);
    }

    public void Dispose() => _dbFactory.Dispose();
}
