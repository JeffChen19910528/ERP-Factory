using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CompletePutAwayTask;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayBin;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ConfirmPutAwayItem;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CreatePutAwayTask;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.ResolvePutAwayException;
using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.PutAway;

/// <summary>
/// True end-to-end proof of the Put-away pipeline against a real SQLite-backed repository/unit of work,
/// including real seeded Bin rows: Create (NearestEmptyBin strategy) -> Assign+Start the linked WarehouseTask
/// -> Confirm Bin -> Confirm Item -> Confirmed -> Complete (asserting the linked WarehouseTask also reaches
/// Completed); Directed Bin-mismatch Exception; Manual Bin-substitution non-Exception; Item-mismatch
/// Exception; ResolveException reset.
/// </summary>
public class PutAwayPipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private IBinRepository BinRepo() => new BinRepository(_dbFactory.Context);

    private IWarehouseTaskRepository WarehouseTaskRepo() => new WarehouseTaskRepository(_dbFactory.Context);

    private IPutAwayTaskRepository PutAwayTaskRepo() => new PutAwayTaskRepository(_dbFactory.Context);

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

    private async Task<Guid> SeedBinAsync(string code)
    {
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, code, "A", "01", "01", "01", BinType.Storage, null, null, null, ActorId);
        BinRepo().Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();
        return bin.Id;
    }

    private async Task<Guid> CreateAsync(PutAwayStrategy strategy, Guid? explicitBinId = null, string? lotNumber = "LOT-1")
    {
        var handler = new CreatePutAwayTaskCommandHandler(
            PutAwayTaskRepo(), WarehouseTaskRepo(), BinRepo(), new BinSearchReadStore(_dbFactory.Context), ActiveWarehouseMock().Object,
            ActiveProductMock().Object, new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());

        var id = await handler.Handle(
            new CreatePutAwayTaskCommand(
                WarehouseId, ProductId, 10m, lotNumber, null, null, strategy, explicitBinId, null, WarehouseTaskPriority.Medium,
                "Purchase.GoodsReceipt", Guid.NewGuid(), null),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    /// <summary>Assign+Start the linked WarehouseTask - a prerequisite Complete() itself requires, mirroring
    /// how a real operator would pick up and start working a Task before physically confirming it.</summary>
    private async Task AssignAndStartLinkedWarehouseTaskAsync(Guid putAwayTaskId)
    {
        var putAwayTask = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new AssignWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new AssignWarehouseTaskCommand(putAwayTask!.WarehouseTaskId, Guid.NewGuid(), "Bob"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new StartWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new StartWarehouseTaskCommand(putAwayTask.WarehouseTaskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Create_NearestEmptyBin_Should_SuggestSeedBin_And_SetWarehouseTaskDestination()
    {
        var binId = await SeedBinAsync("A-01-01-01");

        var putAwayTaskId = await CreateAsync(PutAwayStrategy.NearestEmptyBin);

        var putAwayTask = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        putAwayTask!.SuggestedBinId.Should().Be(binId);
        putAwayTask.IsDirected.Should().BeTrue();

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(putAwayTask.WarehouseTaskId);
        warehouseTask!.DestinationBinId.Should().Be(binId);
    }

    [Fact]
    public async Task FullLifecycle_Should_ConfirmAndComplete_BothWarehouseTaskAndPutAwayTask()
    {
        var binId = await SeedBinAsync("A-01-01-01");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.NearestEmptyBin);
        await AssignAndStartLinkedWarehouseTaskAsync(putAwayTaskId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new ConfirmPutAwayBinCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayBinCommand(putAwayTaskId, "A-01-01-01"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ConfirmPutAwayItemCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayItemCommand(putAwayTaskId, "LOT-1", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var confirmed = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        confirmed!.Status.Should().Be(PutAwayTaskStatus.Confirmed);
        confirmed.ConfirmedBinId.Should().Be(binId);

        await new CompletePutAwayTaskCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new CompletePutAwayTaskCommand(putAwayTaskId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var completed = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        completed!.Status.Should().Be(PutAwayTaskStatus.Completed);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(completed.WarehouseTaskId);
        warehouseTask!.Status.Should().Be(WarehouseTaskStatus.Completed);
    }

    [Fact]
    public async Task ConfirmBin_Directed_Should_FlagException_When_DifferentBinScanned()
    {
        await SeedBinAsync("A-01-01-01");
        var otherBinId = await SeedBinAsync("B-02-02-02");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.FixedBin, otherBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmPutAwayBinCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayBinCommand(putAwayTaskId, "A-01-01-01"), CancellationToken.None);

        var task = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        task!.Status.Should().Be(PutAwayTaskStatus.Exception);
        task.ExceptionReason.Should().Be("PUT_AWAY_BIN_MISMATCH");
    }

    [Fact]
    public async Task ConfirmBin_Manual_Should_AcceptSubstitution_WithoutException()
    {
        var manualChoiceBinId = await SeedBinAsync("A-01-01-01");
        var actualBinId = await SeedBinAsync("B-02-02-02");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.Manual, manualChoiceBinId);

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmPutAwayBinCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayBinCommand(putAwayTaskId, "B-02-02-02"), CancellationToken.None);

        var task = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        task!.Status.Should().Be(PutAwayTaskStatus.Suggested);
        task.ConfirmedBinId.Should().Be(actualBinId);
    }

    [Fact]
    public async Task ConfirmItem_Should_FlagException_When_LotMismatch()
    {
        await SeedBinAsync("A-01-01-01");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.NearestEmptyBin, lotNumber: "LOT-1");

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmPutAwayItemCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayItemCommand(putAwayTaskId, "LOT-2", null, null), CancellationToken.None);

        var task = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        task!.Status.Should().Be(PutAwayTaskStatus.Exception);
        task.ExceptionReason.Should().Be("PUT_AWAY_ITEM_MISMATCH");
    }

    [Fact]
    public async Task ResolveException_Should_ResetTask_ForFreshConfirmation()
    {
        await SeedBinAsync("A-01-01-01");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.NearestEmptyBin, lotNumber: "LOT-1");

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new ConfirmPutAwayItemCommandHandler(PutAwayTaskRepo(), WarehouseTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPutAwayItemCommand(putAwayTaskId, "LOT-WRONG", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ResolvePutAwayExceptionCommandHandler(PutAwayTaskRepo(), unitOfWork, CurrentUser())
            .Handle(new ResolvePutAwayExceptionCommand(putAwayTaskId), CancellationToken.None);

        var task = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        task!.Status.Should().Be(PutAwayTaskStatus.Suggested);
        task.IsItemConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_TaskBelongsToAnotherCompany()
    {
        await SeedBinAsync("A-01-01-01");
        var putAwayTaskId = await CreateAsync(PutAwayStrategy.NearestEmptyBin);

        var task = await PutAwayTaskRepo().GetByIdAsync(putAwayTaskId);
        var act = () => task!.EnsureBelongsToCompany(Guid.NewGuid());

        // Direct aggregate guard check (mirrors PutAwayCompanyGuardTests); confirms the same aggregate
        // loaded through this pipeline is still subject to the guard.
        act.Should().Throw<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
