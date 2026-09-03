using ERP.Modules.Inventory.Application.Batches.Commands.CloseBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.CreateBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.ExpireBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.QuarantineBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.RecallBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.ReleaseBatch;
using ERP.Modules.Inventory.Application.Batches.Commands.UpdateBatchDetails;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchAvailability;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchById;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchHistory;
using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchReservations;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Lots.Commands.CreateLot;
using ERP.Modules.Inventory.Application.Reservations.Commands.ReserveInventory;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Batches;
using ERP.Modules.Inventory.Domain.Reservations.Services;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Batch Management pipeline: Create a Batch record (optionally linked to a
/// real Lot), seed a real StockItem batch via the existing PostGoodsReceiptCommandHandler and a real
/// InventoryReservation allocation via the existing ReserveInventoryCommandHandler, then verify
/// GetBatchAvailabilityQuery/GetBatchHistoryQuery/GetBatchReservationsQuery read both correctly - proving
/// the "no BatchId FK, correlate by (ProductId, BatchNumber) natural key" architecture decision actually
/// works, mirroring LotPipelineEndToEndTests exactly. Also exercises the full status-transition lifecycle,
/// the LotId product-mismatch rejection, and cross-company isolation. Only IProductValidationService/
/// IWarehouseValidationService (the cross-module boundary) are faked via Moq.
/// </summary>
public class BatchPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private IBatchRepository BatchRepo() => new BatchRepository(_dbFactory.Context);

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    private async Task<Guid> CreateBatchAsync(FakeCurrentUserContext currentUser, string batchNumber = "BATCH-1", Guid? lotId = null, Guid? productId = null)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateBatchCommandHandler(BatchRepo(), new LotRepository(_dbFactory.Context), ActiveProductMock().Object, unitOfWork, currentUser);
        return await handler.Handle(
            new CreateBatchCommand(productId ?? ProductId, batchNumber, lotId, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", null),
            CancellationToken.None);
    }

    private async Task<Guid> CreateLotAsync(FakeCurrentUserContext currentUser, Guid productId, string lotNumber = "LOT-1")
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateLotCommandHandler(new LotRepository(_dbFactory.Context), ActiveProductMock().Object, unitOfWork, currentUser);
        return await handler.Handle(new ERP.Modules.Inventory.Application.Lots.Commands.CreateLot.CreateLotCommand(productId, lotNumber, null, null, null, null), CancellationToken.None);
    }

    private async Task SeedStockAsync(decimal quantity, string batchNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, null, batchNumber, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    /// <summary>Reservation allocation picks a lot/batch via FIFO/FEFO automatically - there is only one
    /// seeded batch in these tests, so it is the one allocated against.</summary>
    private async Task SeedReservationAsync(decimal quantity, FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var allocationService = new ReservationAllocationService(new StockItemRepository(_dbFactory.Context), new FifoFefoAllocationStrategy());
        var reservationRepository = new InventoryReservationRepository(_dbFactory.Context);
        var handler = new ReserveInventoryCommandHandler(
            reservationRepository, ActiveProductMock().Object, ActiveWarehouseMock().Object, allocationService, unitOfWork, currentUser);

        await handler.Handle(
            new ReserveInventoryCommand("Sales.SalesOrder", "SO-1", WarehouseId, 0, null, [new ReservationLineInput(ProductId, quantity, WarehouseId)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Create_Should_LinkToRealLot_When_SameProduct()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var lotId = await CreateLotAsync(currentUser, ProductId);
        _dbFactory.Context.ChangeTracker.Clear();

        var batchId = await CreateBatchAsync(currentUser, "BATCH-LINKED", lotId);

        _dbFactory.Context.ChangeTracker.Clear();
        var batch = await BatchRepo().GetByIdAsync(batchId);
        batch!.LotId.Should().Be(lotId);
    }

    [Fact]
    public async Task Create_Should_Throw_When_LotBelongsToDifferentProduct()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var otherProductId = Guid.NewGuid();
        var lotId = await CreateLotAsync(currentUser, otherProductId);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateBatchAsync(currentUser, "BATCH-MISMATCH", lotId);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("BATCH_LOT_PRODUCT_MISMATCH");
    }

    [Fact]
    public async Task GetBatchAvailability_Should_ReadRealStockItem_ByNaturalKey()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "BATCH-1");
        var batchId = await CreateBatchAsync(currentUser);

        var readStore = new BatchAvailabilityReadStore(_dbFactory.Context);
        var handler = new GetBatchAvailabilityQueryHandler(BatchRepo(), readStore, currentUser);

        var availability = await handler.Handle(new GetBatchAvailabilityQuery(batchId), CancellationToken.None);

        availability.TotalOnHandQuantity.Should().Be(10m);
        availability.ByWarehouse.Should().ContainSingle(w => w.WarehouseId == WarehouseId && w.OnHandQuantity == 10m);
    }

    [Fact]
    public async Task GetBatchHistory_Should_ReadRealInventoryTransactions_AcrossReferenceTypes()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "BATCH-1");

        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        await postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(TenantId, CompanyId, ProductId, WarehouseId, 2m, null,
                ERP.Modules.Inventory.Domain.Transactions.InventoryTransactionDirection.In, TransactionDate,
                "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId, BatchNumber: "BATCH-1"),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var batchId = await CreateBatchAsync(currentUser);

        var readStore = new BatchHistoryReadStore(_dbFactory.Context);
        var handler = new GetBatchHistoryQueryHandler(BatchRepo(), readStore, currentUser);

        var history = await handler.Handle(new GetBatchHistoryQuery(batchId), CancellationToken.None);

        history.Should().HaveCount(2, "both the Receipt and the Cycle-Count-sourced Adjustment carried this Batch's own BatchNumber");
        history.Select(h => h.ReferenceType).Should().Contain(["Purchase.GoodsReceipt", "Inventory.CycleCountTask"]);
    }

    [Fact]
    public async Task GetBatchReservations_Should_ReadRealReservationAllocation()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "BATCH-1");
        await SeedReservationAsync(4m, currentUser);
        var batchId = await CreateBatchAsync(currentUser);

        var readStore = new BatchReservationsReadStore(_dbFactory.Context);
        var handler = new GetBatchReservationsQueryHandler(BatchRepo(), readStore, currentUser);

        var reservations = await handler.Handle(new GetBatchReservationsQuery(batchId), CancellationToken.None);

        reservations.Should().ContainSingle(r => r.SourceModule == "Sales.SalesOrder" && r.SourceEntityId == "SO-1" && r.Quantity == 4m);
    }

    [Fact]
    public async Task FullStatusLifecycle_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var batchId = await CreateBatchAsync(currentUser);
        var batchRepository = BatchRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new QuarantineBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new QuarantineBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Quarantined);

        await new ReleaseBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new ReleaseBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Active);

        await new UpdateBatchDetailsCommandHandler(batchRepository, new LotRepository(_dbFactory.Context), unitOfWork, currentUser)
            .Handle(new UpdateBatchDetailsCommand(batchId, null, new DateOnly(2026, 3, 1), new DateOnly(2027, 3, 1), "SUP-2", "corrected"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.SupplierBatchNumber.Should().Be("SUP-2");

        await new RecallBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new RecallBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Recalled);

        await new CloseBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new CloseBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Closed);
    }

    [Fact]
    public async Task Expire_And_Close_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var batchId = await CreateBatchAsync(currentUser, "BATCH-EXP");
        var batchRepository = BatchRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new ExpireBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new ExpireBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Expired);

        await new CloseBatchCommandHandler(batchRepository, unitOfWork, currentUser).Handle(new CloseBatchCommand(batchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await batchRepository.GetByIdAsync(batchId))!.Status.Should().Be(BatchStatus.Closed);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_BatchBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var batchId = await CreateBatchAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetBatchByIdQueryHandler(BatchRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetBatchByIdQuery(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Quarantine_Should_Throw_NotFound_When_BatchBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var batchId = await CreateBatchAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new QuarantineBatchCommandHandler(BatchRepo(), unitOfWork, otherCompanyUser);

        var act = () => handler.Handle(new QuarantineBatchCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
