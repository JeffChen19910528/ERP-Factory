using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Lots.Commands.CloseLot;
using ERP.Modules.Inventory.Application.Lots.Commands.CreateLot;
using ERP.Modules.Inventory.Application.Lots.Commands.ExpireLot;
using ERP.Modules.Inventory.Application.Lots.Commands.QuarantineLot;
using ERP.Modules.Inventory.Application.Lots.Commands.RecallLot;
using ERP.Modules.Inventory.Application.Lots.Commands.ReleaseLot;
using ERP.Modules.Inventory.Application.Lots.Commands.UpdateLotDetails;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotAvailability;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotById;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotHistory;
using ERP.Modules.Inventory.Application.Lots.Queries.GetLotReservations;
using ERP.Modules.Inventory.Application.Reservations.Commands.ReserveInventory;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Lots;
using ERP.Modules.Inventory.Domain.Reservations.Services;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Lot Management pipeline: Create a Lot record, seed a real StockItem lot via
/// the existing PostGoodsReceiptCommandHandler and a real InventoryReservation allocation via the existing
/// ReserveInventoryCommandHandler, then verify GetLotAvailabilityQuery/GetLotHistoryQuery/
/// GetLotReservationsQuery read both correctly - proving the "no LotId FK, correlate by (ProductId,
/// LotNumber) natural key" architecture decision actually works. Also exercises the full status-transition
/// lifecycle and cross-company isolation. Only IProductValidationService/IWarehouseValidationService (the
/// cross-module boundary) are faked via Moq - repository, unit of work, and every read store are the real
/// production implementation.
/// </summary>
public class LotPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private ILotRepository LotRepo() => new LotRepository(_dbFactory.Context);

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

    private async Task<Guid> CreateLotAsync(FakeCurrentUserContext currentUser, string lotNumber = "LOT-1")
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new CreateLotCommandHandler(LotRepo(), ActiveProductMock().Object, unitOfWork, currentUser);
        return await handler.Handle(new CreateLotCommand(ProductId, lotNumber, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", null), CancellationToken.None);
    }

    private async Task SeedStockAsync(decimal quantity, string lotNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, lotNumber, null, null, TransactionDate, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    /// <summary>Reservation allocation picks a lot via FIFO/FEFO automatically - there is only one seeded
    /// lot in these tests, so it is the one allocated against.</summary>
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
    public async Task GetLotAvailability_Should_ReadRealStockItem_ByNaturalKey()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "LOT-1");
        var lotId = await CreateLotAsync(currentUser);

        var readStore = new LotAvailabilityReadStore(_dbFactory.Context);
        var handler = new GetLotAvailabilityQueryHandler(LotRepo(), readStore, currentUser);

        var availability = await handler.Handle(new GetLotAvailabilityQuery(lotId), CancellationToken.None);

        availability.TotalOnHandQuantity.Should().Be(10m);
        availability.ByWarehouse.Should().ContainSingle(w => w.WarehouseId == WarehouseId && w.OnHandQuantity == 10m);
    }

    [Fact]
    public async Task GetLotHistory_Should_ReadRealInventoryTransactions_AcrossReferenceTypes()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "LOT-1");

        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        await postingService.PostAdjustmentAsync(
            new PostAdjustmentRequest(TenantId, CompanyId, ProductId, WarehouseId, 2m, "LOT-1",
                ERP.Modules.Inventory.Domain.Transactions.InventoryTransactionDirection.In, TransactionDate,
                "Inventory.CycleCountTask", Guid.NewGuid(), null, ActorId),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var lotId = await CreateLotAsync(currentUser);

        var readStore = new LotHistoryReadStore(_dbFactory.Context);
        var handler = new GetLotHistoryQueryHandler(LotRepo(), readStore, currentUser);

        var history = await handler.Handle(new GetLotHistoryQuery(lotId), CancellationToken.None);

        history.Should().HaveCount(2);
        history.Select(h => h.ReferenceType).Should().Contain(["Purchase.GoodsReceipt", "Inventory.CycleCountTask"]);
    }

    [Fact]
    public async Task GetLotReservations_Should_ReadRealReservationAllocation()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await SeedStockAsync(10m, "LOT-1");
        await SeedReservationAsync(4m, currentUser);
        var lotId = await CreateLotAsync(currentUser);

        var readStore = new LotReservationsReadStore(_dbFactory.Context);
        var handler = new GetLotReservationsQueryHandler(LotRepo(), readStore, currentUser);

        var reservations = await handler.Handle(new GetLotReservationsQuery(lotId), CancellationToken.None);

        reservations.Should().ContainSingle(r => r.SourceModule == "Sales.SalesOrder" && r.SourceEntityId == "SO-1" && r.Quantity == 4m);
    }

    [Fact]
    public async Task FullStatusLifecycle_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var lotId = await CreateLotAsync(currentUser);
        var lotRepository = LotRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new QuarantineLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new QuarantineLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Quarantined);

        await new ReleaseLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new ReleaseLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Active);

        await new UpdateLotDetailsCommandHandler(lotRepository, unitOfWork, currentUser)
            .Handle(new UpdateLotDetailsCommand(lotId, new DateOnly(2026, 3, 1), new DateOnly(2027, 3, 1), "SUP-2", "corrected"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.SupplierLotNumber.Should().Be("SUP-2");

        await new RecallLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new RecallLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Recalled);

        await new CloseLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new CloseLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Closed);
    }

    [Fact]
    public async Task Expire_And_Close_Should_ReachClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var lotId = await CreateLotAsync(currentUser, "LOT-EXP");
        var lotRepository = LotRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new ExpireLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new ExpireLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Expired);

        await new CloseLotCommandHandler(lotRepository, unitOfWork, currentUser).Handle(new CloseLotCommand(lotId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        (await lotRepository.GetByIdAsync(lotId))!.Status.Should().Be(LotStatus.Closed);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_LotBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var lotId = await CreateLotAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetLotByIdQueryHandler(LotRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetLotByIdQuery(lotId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Quarantine_Should_Throw_NotFound_When_LotBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var lotId = await CreateLotAsync(currentUser);

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var handler = new QuarantineLotCommandHandler(LotRepo(), unitOfWork, otherCompanyUser);

        var act = () => handler.Handle(new QuarantineLotCommand(lotId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
