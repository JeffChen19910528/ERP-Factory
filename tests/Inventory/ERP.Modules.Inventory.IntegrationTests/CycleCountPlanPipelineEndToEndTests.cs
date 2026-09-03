using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CancelCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CompleteCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.CreateCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.RecordPhysicalCount;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.RequestCycleCountTaskRecount;
using ERP.Modules.Inventory.Application.CycleCounts.Commands.SubmitCycleCountPlan;
using ERP.Modules.Inventory.Application.CycleCounts.EventHandlers;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.GetCycleCountPlanById;
using ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.CycleCounts;
using ERP.Modules.Inventory.Infrastructure.ExternalServices;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Cycle Count pipeline: Create (System Quantity resolved from a real seeded
/// StockItem) -> Physical Count -> Submit -> Workflow announces a final Approved outcome (status Approved, no
/// Inventory call yet) -> Complete -> Inventory Adjustment posted only for the non-zero-variance Task ->
/// Completed; plus Recount, Cancel, a rejected Workflow outcome, and cross-company isolation. Only
/// IProductValidationService/IWarehouseValidationService (the cross-module boundary) are faked via Moq -
/// repository, unit of work, and the posting service are the real production implementation, so this also
/// proves PostAdjustmentAsync's real effect on StockItem.OnHandQuantity.
/// </summary>
public class CycleCountPlanPipelineEndToEndTests : IDisposable
{
    private readonly InventoryDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly DateOnly PlanDate = new(2026, 7, 20);

    private ICycleCountPlanRepository PlanRepo() => new CycleCountPlanRepository(_dbFactory.Context);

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

    /// <summary>Seeds a real StockItem lot (via the same PostReceiptAsync path Goods Receipt uses) so a Cycle
    /// Count Plan's Create can resolve a real, non-zero SystemQuantity.</summary>
    private async Task SeedStockAsync(decimal quantity, string lotNumber = "LOT-1")
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var handler = new PostGoodsReceiptCommandHandler(postingService, ActiveProductMock().Object, ActiveWarehouseMock().Object, currentUser);

        await handler.Handle(
            new PostGoodsReceiptCommand(ProductId, WarehouseId, quantity, lotNumber, null, null, PlanDate, "Test.Seed", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
    }

    private CreateCycleCountPlanCommandHandler CreatePlanHandler(FakeCurrentUserContext currentUser)
    {
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        return new CreateCycleCountPlanCommandHandler(
            PlanRepo(), new StockItemRepository(_dbFactory.Context), ActiveProductMock().Object, ActiveWarehouseMock().Object,
            new CycleCountNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveCompleteAndPostInventoryAdjustment_ForNonZeroVarianceOnly()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var planRepository = PlanRepo();
        var plan = await planRepository.GetByIdAsync(planId);
        plan!.Tasks.Single().SystemQuantity.Should().Be(10m, "SystemQuantity must be resolved from the real seeded StockItem");
        var taskId = plan.Tasks.Single().Id;

        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var recordCountHandler = new RecordPhysicalCountCommandHandler(planRepository, unitOfWork, currentUser);
        await recordCountHandler.Handle(new RecordPhysicalCountCommand(planId, taskId, 13m, "found extra"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitCycleCountPlanCommandHandler(
            planRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync("CycleCountApproval", "Inventory.CycleCount", It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitCycleCountPlanCommand(planId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new CycleCountWorkflowOutcomeHandler(planRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.CycleCount", planId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await planRepository.GetByIdAsync(planId);
        approved!.Status.Should().Be(CycleCountPlanStatus.Approved);

        var postingService = new InventoryPostingService(
            new InventoryTransactionRepository(_dbFactory.Context), new StockItemRepository(_dbFactory.Context), unitOfWork);
        var completeHandler = new CompleteCycleCountPlanCommandHandler(planRepository, postingService, unitOfWork, currentUser);
        await completeHandler.Handle(new CompleteCycleCountPlanCommand(planId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var completed = await planRepository.GetByIdAsync(planId);
        completed!.Status.Should().Be(CycleCountPlanStatus.Completed);

        var stockItems = await new StockItemRepository(_dbFactory.Context).GetAvailableAsync(CompanyId, ProductId, WarehouseId);
        stockItems.Should().ContainSingle(s => s.LotNumber == "LOT-1" && s.OnHandQuantity == 13m, "the +3 surplus must have been posted as an Inventory Adjustment");
    }

    [Fact]
    public async Task Complete_Should_SkipPosting_When_VarianceIsZero()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var planRepository = PlanRepo();
        var plan = await planRepository.GetByIdAsync(planId);
        var taskId = plan!.Tasks.Single().Id;

        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new RecordPhysicalCountCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new RecordPhysicalCountCommand(planId, taskId, 10m, null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var workflowInstanceId = Guid.NewGuid();
        await new SubmitCycleCountPlanCommandHandler(
                planRepository, Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
                unitOfWork, currentUser)
            .Handle(new SubmitCycleCountPlanCommand(planId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new CycleCountWorkflowOutcomeHandler(planRepository, unitOfWork)
            .Handle(new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.CycleCount", planId.ToString(), IsApproved: true, IsFinal: true, Reason: null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        var completeHandler = new CompleteCycleCountPlanCommandHandler(planRepository, inventoryPostingService.Object, unitOfWork, currentUser);
        await completeHandler.Handle(new CompleteCycleCountPlanCommand(planId), CancellationToken.None);

        inventoryPostingService.Verify(
            s => s.PostAdjustmentAsync(It.IsAny<PostAdjustmentRequest>(), It.IsAny<CancellationToken>()),
            Times.Never, "a Task whose count matched the book must never post an Inventory Adjustment");
    }

    [Fact]
    public async Task Submit_Should_Throw_When_AnyTaskPending()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitCycleCountPlanCommandHandler(PlanRepo(), Mock.Of<IWorkflowService>(), unitOfWork, currentUser);

        var act = () => submitHandler.Handle(new SubmitCycleCountPlanCommand(planId), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("CYCLE_COUNT_TASKS_INCOMPLETE");
    }

    [Fact]
    public async Task RequestRecount_Should_AllowCountingAgain()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var planRepository = PlanRepo();
        var taskId = (await planRepository.GetByIdAsync(planId))!.Tasks.Single().Id;

        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new RecordPhysicalCountCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new RecordPhysicalCountCommand(planId, taskId, 8m, null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new RequestCycleCountTaskRecountCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new RequestCycleCountTaskRecountCommand(planId, taskId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var afterRecount = (await planRepository.GetByIdAsync(planId))!.Tasks.Single();
        afterRecount.Status.Should().Be(CycleCountTaskStatus.Pending);
        afterRecount.RecountCount.Should().Be(1);

        await new RecordPhysicalCountCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new RecordPhysicalCountCommand(planId, taskId, 10m, null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var final = (await planRepository.GetByIdAsync(planId))!.Tasks.Single();
        final.Variance.Should().Be(0m);
    }

    [Fact]
    public async Task WorkflowOutcome_Should_Cancel_When_Rejected()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var planRepository = PlanRepo();
        var taskId = (await planRepository.GetByIdAsync(planId))!.Tasks.Single().Id;
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new RecordPhysicalCountCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new RecordPhysicalCountCommand(planId, taskId, 10m, null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var workflowInstanceId = Guid.NewGuid();
        await new SubmitCycleCountPlanCommandHandler(
                planRepository, Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
                unitOfWork, currentUser)
            .Handle(new SubmitCycleCountPlanCommand(planId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new CycleCountWorkflowOutcomeHandler(planRepository, unitOfWork)
            .Handle(new ApprovalOutcomeAnnounced(workflowInstanceId, "Inventory.CycleCount", planId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not authorized"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await planRepository.GetByIdAsync(planId);
        cancelled!.Status.Should().Be(CycleCountPlanStatus.Cancelled);
    }

    [Fact]
    public async Task Cancel_Should_Succeed_FromDraft()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var planRepository = PlanRepo();
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new CancelCycleCountPlanCommandHandler(planRepository, unitOfWork, currentUser)
            .Handle(new CancelCycleCountPlanCommand(planId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await planRepository.GetByIdAsync(planId);
        cancelled!.Status.Should().Be(CycleCountPlanStatus.Cancelled);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_PlanBelongsToAnotherCompany()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetCycleCountPlanByIdQueryHandler(PlanRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetCycleCountPlanByIdQuery(planId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_PlanBelongsToAnotherCompany()
    {
        await SeedStockAsync(10m);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = CreatePlanHandler(currentUser);
        var planId = await createHandler.Handle(
            new CreateCycleCountPlanCommand(WarehouseId, PlanDate, null, [new CreateCycleCountTaskInput(ProductId, "LOT-1", null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new InventoryUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitCycleCountPlanCommandHandler(PlanRepo(), Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitCycleCountPlanCommand(planId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
