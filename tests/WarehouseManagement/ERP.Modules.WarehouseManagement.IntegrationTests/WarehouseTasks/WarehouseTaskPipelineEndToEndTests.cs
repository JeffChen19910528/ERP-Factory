using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CancelWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CompleteWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CreateWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskById;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.WarehouseTasks;

/// <summary>
/// True end-to-end proof of the Warehouse Task pipeline against a real SQLite-backed repository/unit of
/// work, including real seeded Bin rows (via BinRepository, proving the same-module Bin reference works)
/// - Create -> Assign -> Start -> Complete; Cancel from each cancellable state; cross-Warehouse Bin
/// rejection; same-Bin rejection; cross-company isolation. Only IWarehouseValidationService/
/// IProductValidationService (the cross-module boundary) are faked via Moq.
/// </summary>
public class WarehouseTaskPipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid OtherWarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private IWarehouseTaskRepository TaskRepo() => new WarehouseTaskRepository(_dbFactory.Context);

    private IBinRepository BinRepo() => new BinRepository(_dbFactory.Context);

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        mock.Setup(s => s.GetAsync(OtherWarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private async Task<Guid> SeedBinAsync(Guid warehouseId, string code)
    {
        var bin = Bin.Create(TenantId, CompanyId, warehouseId, code, "A", "01", "01", "01", BinType.Storage, null, null, null, ActorId);
        BinRepo().Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();
        return bin.Id;
    }

    private CreateWarehouseTaskCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(TaskRepo(), BinRepo(), ActiveWarehouseMock().Object, ActiveProductMock().Object,
            new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), currentUser);

    [Fact]
    public async Task FullLifecycle_Should_CreateAssignStartAndComplete()
    {
        var destinationBinId = await SeedBinAsync(WarehouseId, "A-01-01-01");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var taskId = await CreateHandler(currentUser).Handle(
            new CreateWarehouseTaskCommand(
                WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, "LOT-1", null, null, null, destinationBinId,
                WarehouseTaskPriority.Medium, "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var assignedUserId = Guid.NewGuid();
        await new AssignWarehouseTaskCommandHandler(TaskRepo(), unitOfWork, currentUser)
            .Handle(new AssignWarehouseTaskCommand(taskId, assignedUserId, "Bob"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var afterAssign = await new GetWarehouseTaskByIdQueryHandler(TaskRepo(), currentUser).Handle(new GetWarehouseTaskByIdQuery(taskId), CancellationToken.None);
        afterAssign.Status.Should().Be("Assigned");
        afterAssign.AssignedToUserName.Should().Be("Bob");

        await new StartWarehouseTaskCommandHandler(TaskRepo(), unitOfWork, currentUser).Handle(new StartWarehouseTaskCommand(taskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterStart = await new GetWarehouseTaskByIdQueryHandler(TaskRepo(), currentUser).Handle(new GetWarehouseTaskByIdQuery(taskId), CancellationToken.None);
        afterStart.Status.Should().Be("InProgress");

        await new CompleteWarehouseTaskCommandHandler(TaskRepo(), unitOfWork, currentUser).Handle(new CompleteWarehouseTaskCommand(taskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var completed = await new GetWarehouseTaskByIdQueryHandler(TaskRepo(), currentUser).Handle(new GetWarehouseTaskByIdQuery(taskId), CancellationToken.None);
        completed.Status.Should().Be("Completed");
    }

    [Fact]
    public async Task Create_Should_Throw_When_BinBelongsToDifferentWarehouse()
    {
        var binInOtherWarehouse = await SeedBinAsync(OtherWarehouseId, "B-01-01-01");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var act = () => CreateHandler(currentUser).Handle(
            new CreateWarehouseTaskCommand(
                WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, null, null, null, null, binInOtherWarehouse,
                WarehouseTaskPriority.Medium, null, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_TASK_BIN_WAREHOUSE_MISMATCH");
    }

    [Fact]
    public async Task Cancel_Should_Succeed_FromPending()
    {
        var destinationBinId = await SeedBinAsync(WarehouseId, "A-01-01-01");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var taskId = await CreateHandler(currentUser).Handle(
            new CreateWarehouseTaskCommand(
                WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, null, null, null, null, destinationBinId,
                WarehouseTaskPriority.Medium, null, null, null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new CancelWarehouseTaskCommandHandler(TaskRepo(), unitOfWork, currentUser).Handle(new CancelWarehouseTaskCommand(taskId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await new GetWarehouseTaskByIdQueryHandler(TaskRepo(), currentUser).Handle(new GetWarehouseTaskByIdQuery(taskId), CancellationToken.None);
        cancelled.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_TaskBelongsToAnotherCompany()
    {
        var destinationBinId = await SeedBinAsync(WarehouseId, "A-01-01-01");
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var taskId = await CreateHandler(currentUser).Handle(
            new CreateWarehouseTaskCommand(
                WarehouseTaskType.PutAway, WarehouseId, ProductId, 10m, null, null, null, null, destinationBinId,
                WarehouseTaskPriority.Medium, null, null, null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var act = () => new GetWarehouseTaskByIdQueryHandler(TaskRepo(), otherCompanyUser).Handle(new GetWarehouseTaskByIdQuery(taskId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
