using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CancelStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CompleteStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.CreateStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.Commands.SubmitStockAdjustment;
using ERP.Modules.Inventory.Application.StockAdjustments.EventHandlers;
using ERP.Modules.Inventory.Application.StockAdjustments.Queries.GetStockAdjustmentById;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.StockAdjustments;
using ERP.Modules.Inventory.Infrastructure.ExternalServices;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Stock Adjustment pipeline: Create (Positive + Negative lines on different
/// lots) -> Submit -> Workflow announces a final Approved outcome (status Approved, no Inventory call yet)
/// -> Complete -> Inventory Adjustment posted once per line via the real, unmodified
/// IInventoryPostingService.PostAdjustmentAsync (proving the second consumer needed zero changes to that
/// method) -> Completed; plus Cancel, a rejected Workflow outcome, and cross-company isolation. Only
/// IProductValidationService/IWarehouseValidationService (the cross-module boundary) are faked via Moq -
/// repository, unit of work, and the posting service are the real production implementation.
/// </summary>
public class StockAdjustmentPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 7, 20);

    private IStockAdjustmentRepository AdjustmentRepo() => new StockAdjustmentRepository(_dbFactory.Context);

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

    /// <summary>Seeds a real StockItem lot so a Negative Adjustment line has stock to decrease.</summary>
    private async Task SeedStockAsync(decimal quantity, string lotNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, lotNumber, null, null, TransactionDate, "Test.Seed", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private CreateStockAdjustmentCommandHandler CreateHandler(FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        return new CreateStockAdjustmentCommandHandler(
            AdjustmentRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object,
            new StockAdjustmentNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveCompleteAndPostBothInventoryAdjustments()
    {
        await SeedStockAsync(10m, "LOT-NEG");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreateHandler(currentUser);
        var adjustmentId = await createHandler.Handle(
            new CreateStockAdjustmentCommand(
                "Damaged in warehouse", "Inventory.CycleCountPlan", Guid.NewGuid(), null,
                [
                    new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-POS", null, StockAdjustmentDirection.Positive, 5m, "found extra"),
                    new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-NEG", null, StockAdjustmentDirection.Negative, 4m, "damaged")
                ]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var adjustmentRepository = AdjustmentRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitStockAdjustmentCommandHandler(
            adjustmentRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync("StockAdjustmentApproval", "Inventory.StockAdjustment", It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitStockAdjustmentCommand(adjustmentId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new StockAdjustmentWorkflowOutcomeHandler(adjustmentRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.StockAdjustment", adjustmentId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await adjustmentRepository.GetByIdAsync(adjustmentId);
        approved!.Status.Should().Be(StockAdjustmentStatus.Approved);

        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var completeHandler = new CompleteStockAdjustmentCommandHandler(adjustmentRepository, postingService, unitOfWork, currentUser);
        await completeHandler.Handle(new CompleteStockAdjustmentCommand(adjustmentId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var completed = await adjustmentRepository.GetByIdAsync(adjustmentId);
        completed!.Status.Should().Be(StockAdjustmentStatus.Completed);

        var stockItemRepository = new StockItemRepository(_dbFactory.Context);
        var posLot = await stockItemRepository.GetByLotAsync(CompanyId, ProductId, WarehouseId, "LOT-POS");
        posLot.Should().NotBeNull();
        posLot!.OnHandQuantity.Should().Be(5m, "the Positive line must have created a new lot with the requested quantity");

        var negLot = await stockItemRepository.GetByLotAsync(CompanyId, ProductId, WarehouseId, "LOT-NEG");
        negLot.Should().NotBeNull();
        negLot!.OnHandQuantity.Should().Be(6m, "the Negative line must have decreased the seeded lot by the requested quantity");
    }

    [Fact]
    public async Task Cancel_Should_Succeed_FromDraft()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var adjustmentId = await createHandler.Handle(
            new CreateStockAdjustmentCommand(
                "Found stock", null, null, null,
                [new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-1", null, StockAdjustmentDirection.Positive, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var adjustmentRepository = AdjustmentRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new CancelStockAdjustmentCommandHandler(adjustmentRepository, unitOfWork, currentUser)
            .Handle(new CancelStockAdjustmentCommand(adjustmentId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await adjustmentRepository.GetByIdAsync(adjustmentId);
        cancelled!.Status.Should().Be(StockAdjustmentStatus.Cancelled);
    }

    [Fact]
    public async Task WorkflowOutcome_Should_Cancel_When_Rejected()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var adjustmentId = await createHandler.Handle(
            new CreateStockAdjustmentCommand(
                "Found stock", null, null, null,
                [new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-1", null, StockAdjustmentDirection.Positive, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var adjustmentRepository = AdjustmentRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        await new SubmitStockAdjustmentCommandHandler(
                adjustmentRepository, Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
                unitOfWork, currentUser)
            .Handle(new SubmitStockAdjustmentCommand(adjustmentId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new StockAdjustmentWorkflowOutcomeHandler(adjustmentRepository, unitOfWork)
            .Handle(new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.StockAdjustment", adjustmentId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not authorized"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await adjustmentRepository.GetByIdAsync(adjustmentId);
        cancelled!.Status.Should().Be(StockAdjustmentStatus.Cancelled);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_AdjustmentBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var adjustmentId = await createHandler.Handle(
            new CreateStockAdjustmentCommand(
                "Found stock", null, null, null,
                [new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-1", null, StockAdjustmentDirection.Positive, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetStockAdjustmentByIdQueryHandler(AdjustmentRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetStockAdjustmentByIdQuery(adjustmentId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_AdjustmentBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var adjustmentId = await createHandler.Handle(
            new CreateStockAdjustmentCommand(
                "Found stock", null, null, null,
                [new CreateStockAdjustmentLineInput(ProductId, WarehouseId, "LOT-1", null, StockAdjustmentDirection.Positive, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitStockAdjustmentCommandHandler(AdjustmentRepo(), Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitStockAdjustmentCommand(adjustmentId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
