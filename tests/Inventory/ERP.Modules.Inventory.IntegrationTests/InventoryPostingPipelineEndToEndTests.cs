using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Queries.GetStockBalance;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Transactions;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Inventory Stock Ledger Foundation pipeline: PostGoodsReceiptCommand ->
/// IInventoryPostingService.PostReceiptAsync -> a new StockItem lot + one InventoryTransaction; a repeat
/// post with the same reference is idempotent; posting against an existing lot uses AdjustOnHand instead of
/// creating a duplicate row; GetStockBalanceQuery aggregates correctly across multiple lots. Only
/// IProductValidationService/IWarehouseValidationService (the cross-module boundary) are faked via Moq -
/// repository, unit of work, and the posting service are the real production implementation.
/// </summary>
public class InventoryPostingPipelineEndToEndTests : IDisposable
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

    private PostGoodsReceiptCommandHandler CreateHandler(FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        return new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);
    }

    [Fact]
    public async Task PostGoodsReceipt_Should_CreateNewLot_And_OneInventoryTransaction()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        var referenceId = Guid.NewGuid();

        var transactionId = await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", referenceId, null),
            CancellationToken.None);

        transactionId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-1" && s.OnHandQuantity == 10m);

        var transaction = await new InventoryTransactionRepository(_dbFactory.Context).GetByIdAsync(transactionId);
        transaction.Should().NotBeNull();
        transaction!.ReferenceId.Should().Be(referenceId);
    }

    [Fact]
    public async Task PostGoodsReceipt_Should_BeIdempotent_When_SameReferencePostedTwice()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        var referenceId = Guid.NewGuid();
        var command = new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", referenceId, null);

        var firstId = await handler.Handle(command, CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var secondId = await handler.Handle(command, CancellationToken.None);

        secondId.Should().Be(firstId, "posting the same reference twice must not double-credit stock");

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle();
        stockItems.Single().OnHandQuantity.Should().Be(10m);
    }

    [Fact]
    public async Task PostGoodsReceipt_Should_UseAdjustOnHand_When_PostedAgainstAnExistingLot()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 5m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle("a second receipt against the same lot increases the existing row, not a duplicate");
        stockItems.Single().OnHandQuantity.Should().Be(15m);
    }

    [Fact]
    public async Task GetStockBalance_Should_AggregateAcrossMultipleLots()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 20m, "LOT-2", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var readStore = new StockBalanceReadStore(_dbFactory.Context);
        var queryHandler = new GetStockBalanceQueryHandler(readStore);

        var balance = await queryHandler.Handle(new GetStockBalanceQuery(CompanyId, ProductId, WarehouseId), CancellationToken.None);

        balance.OnHandQuantity.Should().Be(30m);
        balance.ReservedQuantity.Should().Be(0m);
        balance.AvailableQuantity.Should().Be(30m);
    }

    [Fact]
    public async Task GetStockBalance_Should_ReturnZero_When_ProductNeverReceived()
    {
        var readStore = new StockBalanceReadStore(_dbFactory.Context);
        var queryHandler = new GetStockBalanceQueryHandler(readStore);

        var balance = await queryHandler.Handle(new GetStockBalanceQuery(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        balance.OnHandQuantity.Should().Be(0m);
        balance.AvailableQuantity.Should().Be(0m);
    }

    /// <summary>PostIssueAsync was activated (from a NotSupportedException placeholder) for Purchase
    /// Return's own "Return shall create Inventory Issue transactions" requirement - see
    /// docs/specifications/usecases/purchase/PurchaseReturn.md's "Architecture Notes" section.</summary>
    [Fact]
    public async Task PostIssueAsync_Should_DecreaseOnHand_And_CreateIssueTransaction()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var referenceId = Guid.NewGuid();
        var transactionId = await postingService.PostIssueAsync(
            new PostIssueRequest(TenantId, CompanyId, ProductId, WarehouseId, 4m, "LOT-1", TransactionDate, "Purchase.PurchaseReturnLine", referenceId, null, ActorId),
            CancellationToken.None);

        transactionId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-1" && s.OnHandQuantity == 6m);

        var transaction = await new InventoryTransactionRepository(_dbFactory.Context).GetByIdAsync(transactionId);
        transaction!.TransactionType.Should().Be(InventoryTransactionType.Issue);
        transaction.Direction.Should().Be(InventoryTransactionDirection.Out);
        transaction.ReferenceId.Should().Be(referenceId);
    }

    [Fact]
    public async Task PostIssueAsync_Should_BeIdempotent_When_SameReferencePostedTwice()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var referenceId = Guid.NewGuid();
        var request = new PostIssueRequest(TenantId, CompanyId, ProductId, WarehouseId, 4m, "LOT-1", TransactionDate, "Purchase.PurchaseReturnLine", referenceId, null, ActorId);

        var firstId = await postingService.PostIssueAsync(request, CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var secondId = await postingService.PostIssueAsync(request, CancellationToken.None);

        secondId.Should().Be(firstId, "posting the same reference twice must not double-debit stock");

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Single().OnHandQuantity.Should().Be(6m);
    }

    [Fact]
    public async Task PostIssueAsync_Should_Throw_When_InsufficientOnHand()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 5m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var act = () => postingService.PostIssueAsync(
            new PostIssueRequest(TenantId, CompanyId, ProductId, WarehouseId, 10m, "LOT-1", TransactionDate, "Purchase.PurchaseReturnLine", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("INSUFFICIENT_ON_HAND_FOR_ISSUE");
    }

    [Fact]
    public async Task PostIssueAsync_Should_Throw_When_LotNotFound()
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var act = () => postingService.PostIssueAsync(
            new PostIssueRequest(TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-DOES-NOT-EXIST", TransactionDate, "Purchase.PurchaseReturnLine", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("STOCK_LOT_NOT_FOUND");
    }

    /// <summary>PostAdjustmentAsync was activated (from a NotSupportedException placeholder) for Cycle
    /// Count's own "Adjustment Proposal" requirement - see
    /// docs/specifications/usecases/inventory/CycleCount.md's "Architecture Notes" section.</summary>
    [Fact]
    public async Task PostAdjustmentAsync_Should_CreateNewLot_When_DirectionIn_And_NoExistingLot()
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var referenceId = Guid.NewGuid();
        var transactionId = await postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(
                TenantId, CompanyId, ProductId, WarehouseId, 5m, "LOT-NEW", InventoryTransactionDirection.In,
                TransactionDate, "Inventory.CycleCountTask", referenceId, null, ActorId),
            CancellationToken.None);

        transactionId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-NEW" && s.OnHandQuantity == 5m);

        var transaction = await new InventoryTransactionRepository(_dbFactory.Context).GetByIdAsync(transactionId);
        transaction!.TransactionType.Should().Be(InventoryTransactionType.Adjustment);
        transaction.Direction.Should().Be(InventoryTransactionDirection.In);
    }

    [Fact]
    public async Task PostAdjustmentAsync_Should_IncreaseOnHand_When_DirectionIn_And_ExistingLot()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        await postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(
                TenantId, CompanyId, ProductId, WarehouseId, 3m, "LOT-1", InventoryTransactionDirection.In,
                TransactionDate, "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-1" && s.OnHandQuantity == 13m);
    }

    [Fact]
    public async Task PostAdjustmentAsync_Should_DecreaseOnHand_When_DirectionOut()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var transactionId = await postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(
                TenantId, CompanyId, ProductId, WarehouseId, 4m, "LOT-1", InventoryTransactionDirection.Out,
                TransactionDate, "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-1" && s.OnHandQuantity == 6m);

        var transaction = await new InventoryTransactionRepository(_dbFactory.Context).GetByIdAsync(transactionId);
        transaction!.Direction.Should().Be(InventoryTransactionDirection.Out);
    }

    [Fact]
    public async Task PostAdjustmentAsync_Should_Throw_When_DirectionOut_And_LotNotFound()
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var act = () => postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(
                TenantId, CompanyId, ProductId, WarehouseId, 1m, "LOT-DOES-NOT-EXIST", InventoryTransactionDirection.Out,
                TransactionDate, "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("STOCK_LOT_NOT_FOUND");
    }

    [Fact]
    public async Task PostAdjustmentAsync_Should_Throw_When_DirectionOut_And_InsufficientOnHand()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 3m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var act = () => postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(
                TenantId, CompanyId, ProductId, WarehouseId, 10m, "LOT-1", InventoryTransactionDirection.Out,
                TransactionDate, "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT");
    }

    [Fact]
    public async Task PostAdjustmentAsync_Should_BeIdempotent_When_SameReferencePostedTwice()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = CreateHandler(currentUser);
        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, 10m, "LOT-1", null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);

        var referenceId = Guid.NewGuid();
        var request = new PostAdjustmentRequest(
            TenantId, CompanyId, ProductId, WarehouseId, 4m, "LOT-1", InventoryTransactionDirection.Out,
            TransactionDate, "Inventory.CycleCountTask", referenceId, null, ActorId);

        var firstId = await postingService.PostAdjustmentAsync(request, CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var secondId = await postingService.PostAdjustmentAsync(request, CancellationToken.None);

        secondId.Should().Be(firstId, "posting the same reference twice must not double-adjust stock");

        _dbFactory.Context.ChangeTracker.Clear();
        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Single().OnHandQuantity.Should().Be(6m);
    }

    public void Dispose() => _dbFactory.Dispose();
}
