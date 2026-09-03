using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CancelStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CompleteStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.CreateStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.Commands.SubmitStockTransfer;
using ERP.Modules.Inventory.Application.StockTransfers.EventHandlers;
using ERP.Modules.Inventory.Application.StockTransfers.Queries.GetStockTransferById;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.StockTransfers;
using ERP.Modules.Inventory.Infrastructure.ExternalServices;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Stock Transfer pipeline: Create (against a real seeded StockItem lot at the
/// Source Warehouse) -> Submit -> Workflow announces a final Approved outcome (status Approved, no
/// Inventory call yet) -> Complete -> one Goods Issue at the Source Warehouse + one Goods Receipt at the
/// Destination Warehouse posted per line, both via the real, unmodified IInventoryPostingService (proving
/// PostIssueAsync/PostReceiptAsync needed zero changes to serve this third/second consumer) -> Completed;
/// plus Cancel, a rejected Workflow outcome, and cross-company isolation. Only
/// IProductValidationService/IWarehouseValidationService (the cross-module boundary) are faked via Moq -
/// repository, unit of work, and the posting service are the real production implementation.
/// </summary>
public class StockTransferPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SourceWarehouseId = Guid.NewGuid();
    private static readonly Guid DestinationWarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly TransferDate = new(2026, 7, 20);

    private IStockTransferRepository TransferRepo() => new StockTransferRepository(_dbFactory.Context);

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(SourceWarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        mock.Setup(s => s.GetAsync(DestinationWarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    /// <summary>Seeds a real StockItem lot at the Source Warehouse so a Transfer line has stock to move.</summary>
    private async Task SeedStockAsync(decimal quantity, string lotNumber)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, SourceWarehouseId, quantity, lotNumber, null, null, TransferDate, "Test.Seed", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private CreateStockTransferCommandHandler CreateHandler(FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        return new CreateStockTransferCommandHandler(
            TransferRepo(), ActiveProductMock().Object, ActiveWarehouseMock().Object,
            new StockTransferNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveCompleteAndPostIssueAndReceipt()
    {
        await SeedStockAsync(10m, "LOT-1");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreateHandler(currentUser);
        var transferId = await createHandler.Handle(
            new CreateStockTransferCommand(
                SourceWarehouseId, DestinationWarehouseId, "Rebalancing stock", TransferDate, null,
                [new CreateStockTransferLineInput(ProductId, "LOT-1", null, "ZONE-A", "ZONE-B", 6m, "moving stock")]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var transferRepository = TransferRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitStockTransferCommandHandler(
            transferRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync("StockTransferApproval", "Inventory.StockTransfer", It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitStockTransferCommand(transferId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new StockTransferWorkflowOutcomeHandler(transferRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.StockTransfer", transferId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await transferRepository.GetByIdAsync(transferId);
        approved!.Status.Should().Be(StockTransferStatus.Approved);

        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var completeHandler = new CompleteStockTransferCommandHandler(transferRepository, postingService, unitOfWork, currentUser);
        await completeHandler.Handle(new CompleteStockTransferCommand(transferId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var completed = await transferRepository.GetByIdAsync(transferId);
        completed!.Status.Should().Be(StockTransferStatus.Completed);

        var stockItemRepository = new StockItemRepository(_dbFactory.Context);
        var sourceLot = await stockItemRepository.GetByLotAsync(CompanyId, ProductId, SourceWarehouseId, "LOT-1");
        sourceLot.Should().NotBeNull();
        sourceLot!.OnHandQuantity.Should().Be(4m, "the Source Warehouse must have decreased by the transferred quantity");

        var destinationLot = await stockItemRepository.GetByLotAsync(CompanyId, ProductId, DestinationWarehouseId, "LOT-1");
        destinationLot.Should().NotBeNull();
        destinationLot!.OnHandQuantity.Should().Be(6m, "the Destination Warehouse must have received the transferred quantity as a new lot");
    }

    [Fact]
    public async Task Cancel_Should_Succeed_FromDraft()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var transferId = await createHandler.Handle(
            new CreateStockTransferCommand(
                SourceWarehouseId, DestinationWarehouseId, "Rebalancing stock", TransferDate, null,
                [new CreateStockTransferLineInput(ProductId, "LOT-1", null, null, null, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var transferRepository = TransferRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new CancelStockTransferCommandHandler(transferRepository, unitOfWork, currentUser)
            .Handle(new CancelStockTransferCommand(transferId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await transferRepository.GetByIdAsync(transferId);
        cancelled!.Status.Should().Be(StockTransferStatus.Cancelled);
    }

    [Fact]
    public async Task WorkflowOutcome_Should_Cancel_When_Rejected()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var transferId = await createHandler.Handle(
            new CreateStockTransferCommand(
                SourceWarehouseId, DestinationWarehouseId, "Rebalancing stock", TransferDate, null,
                [new CreateStockTransferLineInput(ProductId, "LOT-1", null, null, null, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var transferRepository = TransferRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        await new SubmitStockTransferCommandHandler(
                transferRepository, Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
                unitOfWork, currentUser)
            .Handle(new SubmitStockTransferCommand(transferId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new StockTransferWorkflowOutcomeHandler(transferRepository, unitOfWork)
            .Handle(new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.StockTransfer", transferId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not authorized"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await transferRepository.GetByIdAsync(transferId);
        cancelled!.Status.Should().Be(StockTransferStatus.Cancelled);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_TransferBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var transferId = await createHandler.Handle(
            new CreateStockTransferCommand(
                SourceWarehouseId, DestinationWarehouseId, "Rebalancing stock", TransferDate, null,
                [new CreateStockTransferLineInput(ProductId, "LOT-1", null, null, null, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetStockTransferByIdQueryHandler(TransferRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetStockTransferByIdQuery(transferId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_TransferBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = CreateHandler(currentUser);
        var transferId = await createHandler.Handle(
            new CreateStockTransferCommand(
                SourceWarehouseId, DestinationWarehouseId, "Rebalancing stock", TransferDate, null,
                [new CreateStockTransferLineInput(ProductId, "LOT-1", null, null, null, 3m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitStockTransferCommandHandler(TransferRepo(), Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitStockTransferCommand(transferId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
