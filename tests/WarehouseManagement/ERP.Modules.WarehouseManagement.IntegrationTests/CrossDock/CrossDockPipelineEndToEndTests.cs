using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CancelCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CompleteCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockDestinationBin;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockItem;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ConfirmCrossDockSourceBin;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CreateCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.ResolveCrossDockException;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using CrossDockTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTaskStatus;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.CrossDock;

/// <summary>
/// True end-to-end proof of the Cross Dock pipeline against a real SQLite-backed repository/unit of work,
/// including real seeded Receiving/Staging Bin rows: BinType validation at Create (both positive and
/// rejection cases), full Create -> Assign+Start the linked WarehouseTask -> ConfirmSourceBin -> ConfirmItem
/// -> ConfirmDestinationBin -> Confirmed -> Complete (asserting the linked WarehouseTask also reaches
/// Completed), each of the three mismatch->Exception paths, ResolveException reset, Cancel from each
/// non-terminal state.
/// </summary>
public class CrossDockPipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private IBinRepository BinRepo() => new BinRepository(_dbFactory.Context);

    private IWarehouseTaskRepository WarehouseTaskRepo() => new WarehouseTaskRepository(_dbFactory.Context);

    private ICrossDockTaskRepository CrossDockTaskRepo() => new CrossDockTaskRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    private static Mock<IProductValidationService> ActiveProductMock()
    {
        var mock = new Mock<IProductValidationService>();
        mock.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        return mock;
    }

    private async Task<Guid> SeedBinAsync(string code, BinType binType)
    {
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, code, "A", "01", "01", "01", binType, null, null, null, ActorId);
        BinRepo().Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();
        return bin.Id;
    }

    private async Task<Guid> CreateAsync(Guid sourceBinId, Guid destinationBinId, string? lotNumber = "LOT-1")
    {
        var handler = new CreateCrossDockTaskCommandHandler(
            CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), ActiveWarehouseMock().Object, ActiveProductMock().Object,
            new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());

        var id = await handler.Handle(
            new CreateCrossDockTaskCommand(
                WarehouseId, ProductId, 10m, sourceBinId, destinationBinId, lotNumber, null, null, "Purchase.GoodsReceipt",
                Guid.NewGuid(), "WarehouseManagement.PickListLine", Guid.NewGuid(), null),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    private async Task AssignAndStartLinkedWarehouseTaskAsync(Guid crossDockTaskId)
    {
        var crossDockTask = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new AssignWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new AssignWarehouseTaskCommand(crossDockTask!.WarehouseTaskId, Guid.NewGuid(), "Bob"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new StartWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new StartWarehouseTaskCommand(crossDockTask.WarehouseTaskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Create_Should_Succeed_When_SourceReceivingAndDestinationStaging()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);

        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var crossDockTask = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        crossDockTask!.SourceBinId.Should().Be(sourceBinId);
        crossDockTask.DestinationBinId.Should().Be(destinationBinId);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(crossDockTask.WarehouseTaskId);
        warehouseTask!.TaskType.Should().Be(WarehouseTaskType.CrossDock);
        warehouseTask.SourceBinId.Should().Be(sourceBinId);
        warehouseTask.DestinationBinId.Should().Be(destinationBinId);
    }

    [Fact]
    public async Task Create_Should_Succeed_When_DestinationShipping()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("H-01-01-01", BinType.Shipping);

        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var crossDockTask = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        crossDockTask.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_Should_Throw_When_SourceBinNotReceiving()
    {
        var sourceBinId = await SeedBinAsync("A-01-01-01", BinType.Storage);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);

        var act = () => CreateAsync(sourceBinId, destinationBinId);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("CROSS_DOCK_SOURCE_MUST_BE_RECEIVING");
    }

    [Fact]
    public async Task Create_Should_Throw_When_DestinationNotStagingOrShipping()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("R-02-01-01", BinType.Receiving);

        var act = () => CreateAsync(sourceBinId, destinationBinId);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("CROSS_DOCK_DESTINATION_MUST_BE_STAGING_OR_SHIPPING");
    }

    [Fact]
    public async Task FullLifecycle_Should_ConfirmAndComplete_BothWarehouseTaskAndCrossDockTask()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);
        await AssignAndStartLinkedWarehouseTaskAsync(crossDockTaskId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new ConfirmCrossDockSourceBinCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockSourceBinCommand(crossDockTaskId, "R-01-01-01"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ConfirmCrossDockItemCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockItemCommand(crossDockTaskId, ProductId, "LOT-1", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ConfirmCrossDockDestinationBinCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockDestinationBinCommand(crossDockTaskId, "S-01-01-01"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var confirmed = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        confirmed!.Status.Should().Be(CrossDockTaskStatus.Confirmed);

        await new CompleteCrossDockTaskCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new CompleteCrossDockTaskCommand(crossDockTaskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var completed = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        completed!.Status.Should().Be(CrossDockTaskStatus.Completed);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(completed.WarehouseTaskId);
        warehouseTask!.Status.Should().Be(WarehouseTaskStatus.Completed);
    }

    [Fact]
    public async Task ConfirmSourceBin_Should_FlagException_When_DifferentBinScanned()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var otherBinId = await SeedBinAsync("R-02-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmCrossDockSourceBinCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockSourceBinCommand(crossDockTaskId, "R-02-01-01"), CancellationToken.None);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_SOURCE_BIN_MISMATCH");
        otherBinId.Should().NotBe(sourceBinId);
    }

    [Fact]
    public async Task ConfirmDestinationBin_Should_FlagException_When_DifferentBinScanned()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var otherDestinationBinId = await SeedBinAsync("S-02-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmCrossDockDestinationBinCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockDestinationBinCommand(crossDockTaskId, "S-02-01-01"), CancellationToken.None);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_DESTINATION_BIN_MISMATCH");
        otherDestinationBinId.Should().NotBe(destinationBinId);
    }

    [Fact]
    public async Task ConfirmItem_Should_FlagException_When_LotMismatch()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId, lotNumber: "LOT-1");

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmCrossDockItemCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockItemCommand(crossDockTaskId, ProductId, "LOT-2", null, null), CancellationToken.None);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Exception);
        task.ExceptionReason.Should().Be("CROSS_DOCK_ITEM_MISMATCH");
    }

    [Fact]
    public async Task ConfirmItem_Should_Throw_And_NotChangeState_When_ProductMismatch()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var act = () => new ConfirmCrossDockItemCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockItemCommand(crossDockTaskId, Guid.NewGuid(), "LOT-1", null, null), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("CROSS_DOCK_PRODUCT_MISMATCH");

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Identified);
        task.IsItemConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task ResolveException_Should_ResetTask_ForFreshThreeWayConfirmation()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId, lotNumber: "LOT-1");

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmCrossDockItemCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmCrossDockItemCommand(crossDockTaskId, ProductId, "LOT-WRONG", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ResolveCrossDockExceptionCommandHandler(CrossDockTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ResolveCrossDockExceptionCommand(crossDockTaskId), CancellationToken.None);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Identified);
        task.IsItemConfirmed.Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancel_Should_Succeed_FromNonTerminalStates(bool flagExceptionFirst)
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        if (flagExceptionFirst)
        {
            await new ConfirmCrossDockSourceBinCommandHandler(CrossDockTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
                .Handle(new ConfirmCrossDockSourceBinCommand(crossDockTaskId, "S-01-01-01"), CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();
        }

        await new CancelCrossDockTaskCommandHandler(CrossDockTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new CancelCrossDockTaskCommand(crossDockTaskId), CancellationToken.None);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        task!.Status.Should().Be(CrossDockTaskStatus.Cancelled);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_TaskBelongsToAnotherCompany()
    {
        var sourceBinId = await SeedBinAsync("R-01-01-01", BinType.Receiving);
        var destinationBinId = await SeedBinAsync("S-01-01-01", BinType.Staging);
        var crossDockTaskId = await CreateAsync(sourceBinId, destinationBinId);

        var task = await CrossDockTaskRepo().GetByIdAsync(crossDockTaskId);
        var act = () => task!.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
