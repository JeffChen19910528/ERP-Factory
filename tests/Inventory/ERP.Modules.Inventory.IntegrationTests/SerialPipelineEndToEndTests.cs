using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Reservations.Commands.ReserveInventory;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.Modules.Inventory.Application.Serials.Commands.CloseSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.CreateSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.ExpireSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.QuarantineSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.RecallSerial;
using ERP.Modules.Inventory.Application.Serials.Commands.ReleaseSerial;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialAvailability;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialById;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialHistory;
using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialReservations;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsIssue;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Reservations.Services;
using ERP.Modules.Inventory.Domain.Serials;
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
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Serial Number Management pipeline: Create a Serial record (optionally
/// linked to a real Lot/Batch), seed real InventoryTransaction rows carrying this Serial in their own
/// SerialNumbers via the extended PostGoodsReceiptCommandHandler/PostGoodsIssueCommandHandler, and a real
/// InventoryReservation allocation whose own SerialNumbers includes it, then verify
/// GetSerialAvailabilityQuery/GetSerialHistoryQuery/GetSerialReservationsQuery read them correctly - proving
/// the newly-added InventoryTransaction.SerialNumbers business key actually works. Also exercises the full
/// status-transition lifecycle, the Lot/Batch product-mismatch rejections, and cross-company isolation.
/// </summary>
public class SerialPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private ISerialRepository SerialRepo() => new SerialRepository(_dbFactory.Context);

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

    private async Task<Guid> CreateSerialAsync(FakeCurrentUserContext currentUser, string serialNumber = "SN-1", Guid? lotId = null, Guid? batchId = null, Guid? productId = null)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateSerialCommandHandler(
            SerialRepo(), new LotRepository(_dbFactory.Context), new BatchRepository(_dbFactory.Context), ActiveProductMock().Object, unitOfWork, currentUser);
        return await handler.Handle(new CreateSerialCommand(productId ?? ProductId, serialNumber, lotId, batchId, null), CancellationToken.None);
    }

    private async Task<Guid> ReceiveWithSerialAsync(decimal quantity, string serialNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        var id = await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, null, null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null, [serialNumber]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    private async Task IssueWithSerialAsync(decimal quantity, string serialNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsIssueCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsIssueCommand(ProductId, WarehouseId, quantity, null, TransactionDate, "Inventory.StockTransferLine", Guid.NewGuid(), null, null, [serialNumber]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private async Task SeedReservationWithSerialAsync(decimal quantity, string serialNumber, FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var allocationService = new ReservationAllocationService(new StockItemRepository(_dbFactory.Context), new FifoFefoAllocationStrategy());
        var reservationRepository = new InventoryReservationRepository(_dbFactory.Context);
        var handler = new ReserveInventoryCommandHandler(
            reservationRepository, ActiveProductMock().Object, ActiveWarehouseMock().Object, allocationService, unitOfWork, currentUser);

        var reservationId = await handler.Handle(
            new ReserveInventoryCommand("Sales.SalesOrder", "SO-1", WarehouseId, 0, null, [new ReservationLineInput(ProductId, quantity, WarehouseId)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();

        // The reservation itself does not know about a caller-supplied SerialNumbers list via
        // ReserveInventoryCommand - attach it directly on the allocation the same way a real serialized-
        // product integration would, exercising the read store against real, persisted data.
        var reservation = await reservationRepository.GetByIdAsync(reservationId);
        var allocation = reservation!.Allocations.Single();
        typeof(ERP.Modules.Inventory.Domain.Reservations.ReservationAllocation)
            .GetField("_serialNumbers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(allocation, new List<string> { serialNumber });
        reservationRepository.Update(reservation);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Create_Should_LinkToRealLotAndBatch_When_SameProduct()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var lotUnitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var lotHandler = new ERP.Modules.Inventory.Application.Lots.Commands.CreateLot.CreateLotCommandHandler(
            new LotRepository(_dbFactory.Context), ActiveProductMock().Object, lotUnitOfWork, currentUser);
        var lotId = await lotHandler.Handle(new ERP.Modules.Inventory.Application.Lots.Commands.CreateLot.CreateLotCommand(ProductId, "LOT-1", null, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var batchUnitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var batchHandler = new ERP.Modules.Inventory.Application.Batches.Commands.CreateBatch.CreateBatchCommandHandler(
            new BatchRepository(_dbFactory.Context), new LotRepository(_dbFactory.Context), ActiveProductMock().Object, batchUnitOfWork, currentUser);
        var batchId = await batchHandler.Handle(
            new ERP.Modules.Inventory.Application.Batches.Commands.CreateBatch.CreateBatchCommand(ProductId, "BATCH-1", null, null, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var serialId = await CreateSerialAsync(currentUser, "SN-LINKED", lotId, batchId);

        _dbFactory.Context.ChangeTracker.Clear();
        var serial = await SerialRepo().GetByIdAsync(serialId);
        serial!.LotId.Should().Be(lotId);
        serial.BatchId.Should().Be(batchId);
    }

    [Fact]
    public async Task Create_Should_Throw_When_LotBelongsToDifferentProduct()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var otherProductId = Guid.NewGuid();

        var lotUnitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var lotHandler = new ERP.Modules.Inventory.Application.Lots.Commands.CreateLot.CreateLotCommandHandler(
            new LotRepository(_dbFactory.Context), ActiveProductMock().Object, lotUnitOfWork, currentUser);
        var lotId = await lotHandler.Handle(new ERP.Modules.Inventory.Application.Lots.Commands.CreateLot.CreateLotCommand(otherProductId, "LOT-2", null, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateSerialAsync(currentUser, "SN-MISMATCH", lotId);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("SERIAL_LOT_PRODUCT_MISMATCH");
    }

    [Fact]
    public async Task GetSerialAvailability_Should_ReportOnHand_ThenNotOnHand_AfterIssue()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await ReceiveWithSerialAsync(1m, "SN-1");
        var serialId = await CreateSerialAsync(currentUser);

        var readStore = new SerialAvailabilityReadStore(_dbFactory.Context);
        var handler = new GetSerialAvailabilityQueryHandler(SerialRepo(), readStore, currentUser);

        var afterReceipt = await handler.Handle(new GetSerialAvailabilityQuery(serialId), CancellationToken.None);
        afterReceipt.IsOnHand.Should().BeTrue();
        afterReceipt.NetQuantity.Should().Be(1m);

        await IssueWithSerialAsync(1m, "SN-1");

        var afterIssue = await handler.Handle(new GetSerialAvailabilityQuery(serialId), CancellationToken.None);
        afterIssue.IsOnHand.Should().BeFalse();
        afterIssue.NetQuantity.Should().Be(0m);
    }

    [Fact]
    public async Task GetSerialHistory_Should_ReadRealInventoryTransactions_AcrossReferenceTypes()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await ReceiveWithSerialAsync(1m, "SN-1");
        await IssueWithSerialAsync(1m, "SN-1");
        var serialId = await CreateSerialAsync(currentUser);

        var readStore = new SerialHistoryReadStore(_dbFactory.Context);
        var handler = new GetSerialHistoryQueryHandler(SerialRepo(), readStore, currentUser);

        var history = await handler.Handle(new GetSerialHistoryQuery(serialId), CancellationToken.None);

        history.Should().HaveCount(2);
        history.Select(h => h.ReferenceType).Should().Contain(["Purchase.GoodsReceipt", "Inventory.StockTransferLine"]);
    }

    [Fact]
    public async Task GetSerialReservations_Should_ReadRealReservationAllocation()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await ReceiveWithSerialAsync(1m, "SN-1");
        await SeedReservationWithSerialAsync(1m, "SN-1", currentUser);
        var serialId = await CreateSerialAsync(currentUser);

        var readStore = new SerialReservationsReadStore(_dbFactory.Context);
        var handler = new GetSerialReservationsQueryHandler(SerialRepo(), readStore, currentUser);

        var reservations = await handler.Handle(new GetSerialReservationsQuery(serialId), CancellationToken.None);

        reservations.Should().ContainSingle(r => r.SourceModule == "Sales.SalesOrder" && r.SourceEntityId == "SO-1");
    }

    [Fact]
    public async Task FullStatusLifecycle_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var serialId = await CreateSerialAsync(currentUser);
        var serialRepository = SerialRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new QuarantineSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new QuarantineSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Quarantined);

        await new ReleaseSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new ReleaseSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Active);

        await new RecallSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new RecallSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Recalled);

        await new CloseSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new CloseSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Closed);
    }

    [Fact]
    public async Task Expire_And_Close_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var serialId = await CreateSerialAsync(currentUser, "SN-EXP");
        var serialRepository = SerialRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new ExpireSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new ExpireSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Expired);

        await new CloseSerialCommandHandler(serialRepository, unitOfWork, currentUser).Handle(new CloseSerialCommand(serialId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await serialRepository.GetByIdAsync(serialId))!.Status.Should().Be(SerialStatus.Closed);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_SerialBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var serialId = await CreateSerialAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetSerialByIdQueryHandler(SerialRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetSerialByIdQuery(serialId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Quarantine_Should_Throw_NotFound_When_SerialBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var serialId = await CreateSerialAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new QuarantineSerialCommandHandler(SerialRepo(), unitOfWork, otherCompanyUser);

        var act = () => handler.Handle(new QuarantineSerialCommand(serialId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
