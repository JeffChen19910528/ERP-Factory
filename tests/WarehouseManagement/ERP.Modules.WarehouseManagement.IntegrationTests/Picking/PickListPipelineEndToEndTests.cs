using System.Net.Http;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CancelPickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CompletePickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ConfirmPickListLine;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ReportPickException;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ResolvePickListLineException;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ShortPickPickListLine;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Picking;

/// <summary>
/// True end-to-end proof of the Picking pipeline against a real SQLite-backed repository/unit of work,
/// including real seeded Bin rows, mirroring PutAwayPipelineEndToEndTests' own structure: Create (Directed
/// and Manual) -> Assign+Start each linked WarehouseTask -> Confirm (partial then full) -> Picked -> Complete
/// (asserting linked WarehouseTasks reach Completed and IShipmentPickingService was invoked exactly once);
/// Directed Bin-mismatch Exception; Product-mismatch rejection; Short Pick path; Complete blocked while a
/// Line is non-terminal; ResolveException retains prior PickedQuantity.
/// </summary>
public class PickListPipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private IBinRepository BinRepo() => new BinRepository(_dbFactory.Context);

    private IWarehouseTaskRepository WarehouseTaskRepo() => new WarehouseTaskRepository(_dbFactory.Context);

    private IPickListRepository PickListRepo() => new PickListRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    private IUnitOfWork UnitOfWork() => new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

    private async Task<Guid> SeedBinAsync(string code)
    {
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, code, "A", "01", "01", "01", BinType.Picking, null, null, null, ActorId);
        BinRepo().Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();
        return bin.Id;
    }

    private static Mock<IShipmentReadService> ShipmentReadMock(Guid shipmentId, Guid warehouseId, params Guid[] productIds)
    {
        var lines = productIds.Select(p => new ShipmentLineReadResult(Guid.NewGuid(), p, 10m)).ToList();
        var mock = new Mock<IShipmentReadService>();
        mock.Setup(s => s.GetShipmentAsync(shipmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ShipmentReadResult(shipmentId, warehouseId, "Picking", lines));
        return mock;
    }

    private async Task<Guid> CreateAsync(Guid shipmentId, PickingStrategy strategy, Mock<IShipmentReadService>? shipmentReadMock = null)
    {
        var mock = shipmentReadMock ?? ShipmentReadMock(shipmentId, WarehouseId, ProductId);

        var handler = new CreatePickListCommandHandler(
            PickListRepo(), WarehouseTaskRepo(), new BinSearchReadStore(_dbFactory.Context), mock.Object, UnitOfWork(), CurrentUser());

        var id = await handler.Handle(new CreatePickListCommand(shipmentId, strategy, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    private async Task AssignAndStartAllLinkedWarehouseTasksAsync(Guid pickListId)
    {
        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var unitOfWork = UnitOfWork();

        foreach (var line in pickList!.Lines)
        {
            await new AssignWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
                .Handle(new AssignWarehouseTaskCommand(line.WarehouseTaskId, Guid.NewGuid(), "Bob"), CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();

            await new StartWarehouseTaskCommandHandler(WarehouseTaskRepo(), unitOfWork, CurrentUser())
                .Handle(new StartWarehouseTaskCommand(line.WarehouseTaskId), CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();
        }
    }

    [Fact]
    public async Task Create_Directed_Should_DeriveLinesFromShipment_And_CreateLinkedWarehouseTasks()
    {
        var binId = await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();

        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        pickList!.Lines.Should().ContainSingle();
        var line = pickList.Lines.First();
        line.IsDirected.Should().BeTrue();
        line.SuggestedBinId.Should().Be(binId);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(line.WarehouseTaskId);
        warehouseTask!.TaskType.Should().Be(WarehouseTaskType.Picking);
        warehouseTask.SourceBinId.Should().Be(binId);
    }

    [Fact]
    public async Task Create_Manual_Should_LeaveSuggestedBinNull_ButStillOpenALinkedWarehouseTask()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();

        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Manual);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var line = pickList!.Lines.First();
        line.IsDirected.Should().BeFalse();
        line.SuggestedBinId.Should().BeNull();

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(line.WarehouseTaskId);
        warehouseTask!.SourceBinId.Should().NotBeNull();
    }

    [Fact]
    public async Task FullLifecycle_Should_ConfirmPartialThenFull_Complete_AndInvokeShipmentPickingServiceOnce()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        await AssignAndStartAllLinkedWarehouseTasksAsync(pickListId);

        var unitOfWork = UnitOfWork();
        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;
        var suggestedBinId = pickList.Lines.First().SuggestedBinId!.Value;

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, "A-01-01-01", ProductId, 6m, "LOT-1", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var afterPartial = await PickListRepo().GetByIdAsync(pickListId);
        afterPartial!.Lines.First().PickedQuantity.Should().Be(6m);
        afterPartial.Status.Should().Be(PickListStatus.InProgress);

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, null, ProductId, 4m, "LOT-1", null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var afterFull = await PickListRepo().GetByIdAsync(pickListId);
        afterFull!.Lines.First().PickedQuantity.Should().Be(10m);
        afterFull.Lines.First().LineStatus.Should().Be(PickListLineStatus.Picked);

        var shipmentPickingMock = new Mock<IShipmentPickingService>();
        shipmentPickingMock.Setup(s => s.ConfirmPickingAsync(shipmentId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await new CompletePickListCommandHandler(PickListRepo(), WarehouseTaskRepo(), shipmentPickingMock.Object, unitOfWork, CurrentUser())
            .Handle(new CompletePickListCommand(pickListId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var completed = await PickListRepo().GetByIdAsync(pickListId);
        completed!.Status.Should().Be(PickListStatus.Completed);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(completed.Lines.First().WarehouseTaskId);
        warehouseTask!.Status.Should().Be(WarehouseTaskStatus.Completed);

        shipmentPickingMock.Verify(s => s.ConfirmPickingAsync(shipmentId, It.IsAny<CancellationToken>()), Times.Once);
        _ = suggestedBinId;
    }

    [Fact]
    public async Task ConfirmLine_Directed_Should_FlagException_When_DifferentBinScanned()
    {
        await SeedBinAsync("A-01-01-01");
        var otherBinId = await SeedBinAsync("B-02-02-02");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;

        var unitOfWork = UnitOfWork();
        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, "B-02-02-02", null, null, null, null, null), CancellationToken.None);

        var afterMismatch = await PickListRepo().GetByIdAsync(pickListId);
        afterMismatch!.Lines.First().LineStatus.Should().Be(PickListLineStatus.Exception);
        afterMismatch.Lines.First().ExceptionReason.Should().Be("PICK_BIN_MISMATCH");
        _ = otherBinId;
    }

    [Fact]
    public async Task ConfirmLine_Should_Throw_ProductMismatch_When_WrongProductConfirmed()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;

        var unitOfWork = UnitOfWork();
        var act = async () => await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, null, Guid.NewGuid(), 1m, null, null, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_PRODUCT_MISMATCH");
    }

    [Fact]
    public async Task ShortPick_Should_ReachTerminal_And_CountForCompletion()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        await AssignAndStartAllLinkedWarehouseTasksAsync(pickListId);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;
        var unitOfWork = UnitOfWork();

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, "A-01-01-01", ProductId, 4m, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ShortPickPickListLineCommandHandler(PickListRepo(), unitOfWork, CurrentUser())
            .Handle(new ShortPickPickListLineCommand(pickListId, lineId, "Out of stock on floor"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var afterShortPick = await PickListRepo().GetByIdAsync(pickListId);
        afterShortPick!.Lines.First().LineStatus.Should().Be(PickListLineStatus.ShortPicked);
        afterShortPick.Lines.First().PickedQuantity.Should().Be(4m);

        var shipmentPickingMock = new Mock<IShipmentPickingService>();
        shipmentPickingMock.Setup(s => s.ConfirmPickingAsync(shipmentId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await new CompletePickListCommandHandler(PickListRepo(), WarehouseTaskRepo(), shipmentPickingMock.Object, unitOfWork, CurrentUser())
            .Handle(new CompletePickListCommand(pickListId), CancellationToken.None);

        var completed = await PickListRepo().GetByIdAsync(pickListId);
        completed!.Status.Should().Be(PickListStatus.Completed);
    }

    [Fact]
    public async Task Complete_Should_Throw_PickListHasIncompleteLines_And_NeverCallSalesShipment()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        await AssignAndStartAllLinkedWarehouseTasksAsync(pickListId);

        var unitOfWork = UnitOfWork();
        var shipmentPickingMock = new Mock<IShipmentPickingService>();

        var act = async () => await new CompletePickListCommandHandler(PickListRepo(), WarehouseTaskRepo(), shipmentPickingMock.Object, unitOfWork, CurrentUser())
            .Handle(new CompletePickListCommand(pickListId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_HAS_INCOMPLETE_LINES");
        shipmentPickingMock.Verify(s => s.ConfirmPickingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        pickList!.Status.Should().NotBe(PickListStatus.Completed);
    }

    [Fact]
    public async Task Complete_Should_NotCommit_When_ShipmentPickingServiceThrows()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        await AssignAndStartAllLinkedWarehouseTasksAsync(pickListId);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;
        var unitOfWork = UnitOfWork();

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, "A-01-01-01", ProductId, 10m, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var shipmentPickingMock = new Mock<IShipmentPickingService>();
        shipmentPickingMock.Setup(s => s.ConfirmPickingAsync(shipmentId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Sales unreachable"));

        var act = async () => await new CompletePickListCommandHandler(PickListRepo(), WarehouseTaskRepo(), shipmentPickingMock.Object, unitOfWork, CurrentUser())
            .Handle(new CompletePickListCommand(pickListId), CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
        _dbFactory.Context.ChangeTracker.Clear();

        var reloaded = await PickListRepo().GetByIdAsync(pickListId);
        reloaded!.Status.Should().Be(PickListStatus.InProgress);

        var warehouseTask = await WarehouseTaskRepo().GetByIdAsync(reloaded.Lines.First().WarehouseTaskId);
        warehouseTask!.Status.Should().Be(WarehouseTaskStatus.InProgress);
    }

    [Fact]
    public async Task ResolveException_Should_RetainPickedQuantity_And_ReturnToPending()
    {
        await SeedBinAsync("A-01-01-01");
        var otherBinId = await SeedBinAsync("B-02-02-02");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);
        await AssignAndStartAllLinkedWarehouseTasksAsync(pickListId);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;
        var unitOfWork = UnitOfWork();

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, null, ProductId, 4m, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(pickListId, lineId, "B-02-02-02", null, null, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var afterMismatch = await PickListRepo().GetByIdAsync(pickListId);
        afterMismatch!.Lines.First().LineStatus.Should().Be(PickListLineStatus.Exception);
        afterMismatch.Lines.First().PickedQuantity.Should().Be(4m);

        await new ResolvePickListLineExceptionCommandHandler(PickListRepo(), unitOfWork, CurrentUser())
            .Handle(new ResolvePickListLineExceptionCommand(pickListId, lineId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var resolved = await PickListRepo().GetByIdAsync(pickListId);
        resolved!.Lines.First().LineStatus.Should().Be(PickListLineStatus.Pending);
        resolved.Lines.First().PickedQuantity.Should().Be(4m);
        _ = otherBinId;
    }

    [Fact]
    public async Task ReportException_Should_FlagException_ForStaffReportedIssue()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;
        var unitOfWork = UnitOfWork();

        await new ReportPickExceptionCommandHandler(PickListRepo(), unitOfWork, CurrentUser())
            .Handle(new ReportPickExceptionCommand(pickListId, lineId, "PICK_STOCK_NOT_FOUND"), CancellationToken.None);

        var afterReport = await PickListRepo().GetByIdAsync(pickListId);
        afterReport!.Lines.First().LineStatus.Should().Be(PickListLineStatus.Exception);
        afterReport.Lines.First().ExceptionReason.Should().Be("PICK_STOCK_NOT_FOUND");
    }

    [Fact]
    public async Task Cancel_Should_Succeed_WhilePending_And_Throw_OnceAConfirmationHappened()
    {
        await SeedBinAsync("A-01-01-01");
        var pendingShipmentId = Guid.NewGuid();
        var pendingPickListId = await CreateAsync(pendingShipmentId, PickingStrategy.Directed);
        var unitOfWork = UnitOfWork();

        await new CancelPickListCommandHandler(PickListRepo(), unitOfWork, CurrentUser())
            .Handle(new CancelPickListCommand(pendingPickListId), CancellationToken.None);

        var cancelled = await PickListRepo().GetByIdAsync(pendingPickListId);
        cancelled!.Status.Should().Be(PickListStatus.Cancelled);

        var startedShipmentId = Guid.NewGuid();
        var startedPickListId = await CreateAsync(startedShipmentId, PickingStrategy.Directed);
        var startedPickList = await PickListRepo().GetByIdAsync(startedPickListId);
        var lineId = startedPickList!.Lines.First().Id;

        await new ConfirmPickListLineCommandHandler(PickListRepo(), BinRepo(), unitOfWork, CurrentUser())
            .Handle(new ConfirmPickListLineCommand(startedPickListId, lineId, null, ProductId, 1m, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = async () => await new CancelPickListCommandHandler(PickListRepo(), unitOfWork, CurrentUser())
            .Handle(new CancelPickListCommand(startedPickListId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PICK_LIST_CANNOT_CANCEL");
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_PickListBelongsToAnotherCompany()
    {
        await SeedBinAsync("A-01-01-01");
        var shipmentId = Guid.NewGuid();
        var pickListId = await CreateAsync(shipmentId, PickingStrategy.Directed);

        var pickList = await PickListRepo().GetByIdAsync(pickListId);
        var act = () => pickList!.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
