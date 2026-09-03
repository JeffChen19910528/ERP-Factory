using ERP.BuildingBlocks.Application;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CompletePickList;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.ConfirmPickListLine;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.CancelWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.ChangeWavePriority;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.CreateWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.GenerateWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.ReleaseWave;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveConsolidatedLines;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveRoute;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveZonePickView;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.AssignWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.StartWarehouseTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Waves;

/// <summary>
/// True end-to-end proof of the Wave Picking pipeline against a real SQLite-backed repository/unit of work
/// and a real MediatR pipeline (so WaveCompletionEventHandler/WaveHistoryEventHandler are dispatched exactly
/// as they would be at Host startup) - mirrors PickListPipelineEndToEndTests' own structure.
/// </summary>
public class WavePipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid OtherWarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private async Task<Guid> SeedBinAsync(string code, Guid warehouseId)
    {
        var bin = Bin.Create(TenantId, CompanyId, warehouseId, code, "A", "01", "01", "01", BinType.Picking, null, null, null, ActorId);
        new BinRepository(_dbFactory.Context).Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();
        return bin.Id;
    }

    /// <summary>Creates one Pending PickList (Directed) for the given Warehouse/Shipment, returning its Id.</summary>
    private static async Task<Guid> CreatePickListAsync(IServiceProvider provider, Guid shipmentId)
    {
        var sender = provider.GetRequiredService<ISender>();
        return await sender.Send(new CreatePickListCommand(shipmentId, PickingStrategy.Directed, null, null), CancellationToken.None);
    }

    private async Task CompletePickListAsync(IServiceProvider provider, Guid pickListId)
    {
        var sender = provider.GetRequiredService<ISender>();
        var pickListRepository = provider.GetRequiredService<IPickListRepository>();

        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        foreach (var line in pickList!.Lines)
        {
            await sender.Send(new AssignWarehouseTaskCommand(line.WarehouseTaskId, Guid.NewGuid(), "Bob"), CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();
            await sender.Send(new StartWarehouseTaskCommand(line.WarehouseTaskId), CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();
        }

        pickList = await pickListRepository.GetByIdAsync(pickListId);
        foreach (var line in pickList!.Lines)
        {
            await sender.Send(
                new ConfirmPickListLineCommand(pickListId, line.Id, null, line.ProductId, line.RequestedQuantity, null, null, null),
                CancellationToken.None);
            _dbFactory.Context.ChangeTracker.Clear();
        }

        await sender.Send(new CompletePickListCommand(pickListId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task ManualCreate_Release_Then_CompletingEveryMember_Should_AutoCompleteWave()
    {
        var shipmentAId = Guid.NewGuid();
        var shipmentBId = Guid.NewGuid();

        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentAId, WarehouseId), (shipmentBId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListAId = await CreatePickListAsync(provider, shipmentAId);
        var pickListBId = await CreatePickListAsync(provider, shipmentBId);

        var sender = provider.GetRequiredService<ISender>();
        var waveId = await sender.Send(new CreateWaveCommand(WarehouseId, [pickListAId, pickListBId], WavePriority.High, "Batch"), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await sender.Send(new ReleaseWaveCommand(waveId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var afterRelease = await waveRepository.GetByIdAsync(waveId);
        afterRelease!.Status.Should().Be(WaveStatus.Released);

        await CompletePickListAsync(provider, pickListAId);

        var afterFirstComplete = await waveRepository.GetByIdAsync(waveId);
        afterFirstComplete!.Status.Should().Be(WaveStatus.Released);

        await CompletePickListAsync(provider, pickListBId);

        var afterBothComplete = await waveRepository.GetByIdAsync(waveId);
        afterBothComplete!.Status.Should().Be(WaveStatus.Completed);
    }

    private IServiceProvider RebuildWithShipments(IServiceCollection services, (Guid ShipmentId, Guid WarehouseId)[] shipments)
    {
        services.AddLogging();
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(CreatePickListCommand).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddSingleton(_dbFactory.Context);
        services.AddSingleton<IBinRepository>(sp => new BinRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskRepository>(sp => new WarehouseTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IPickListRepository>(sp => new PickListRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWaveRepository>(sp => new WaveRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IBinSearchReadStore>(sp => new BinSearchReadStore(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskHistoryWriter>(sp => new WarehouseTaskHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton(sp => new WaveHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory.IWaveHistoryWriter>(
            sp => sp.GetRequiredService<WaveHistoryStore>());
        services.AddSingleton<IUnitOfWork>(sp => new WarehouseManagementUnitOfWork(sp.GetRequiredService<WarehouseManagementDbContext>(), sp.GetRequiredService<IPublisher>()));

        var shipmentPickingMock = new Mock<IShipmentPickingService>();
        shipmentPickingMock.Setup(s => s.ConfirmPickingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        services.AddSingleton(shipmentPickingMock.Object);

        var shipmentReadMock = new Mock<IShipmentReadService>();
        foreach (var (shipmentId, warehouseId) in shipments)
        {
            shipmentReadMock.Setup(s => s.GetShipmentAsync(shipmentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ShipmentReadResult(shipmentId, warehouseId, "Picking", [new ShipmentLineReadResult(Guid.NewGuid(), ProductId, 10m)]));
        }

        services.AddSingleton(shipmentReadMock.Object);
        services.AddSingleton<ICurrentUserContext>(new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task GenerateWave_Should_RespectMaxPickLists_And_FifoOrdering()
    {
        var shipmentIds = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, shipmentIds.Select(s => (s, WarehouseId)).ToArray());

        await SeedBinAsync("A-01-01-01", WarehouseId);

        var pickListIds = new List<Guid>();
        foreach (var shipmentId in shipmentIds)
        {
            pickListIds.Add(await CreatePickListAsync(provider, shipmentId));

            // Windows' default system timer resolution (~15ms) can make DateTimeOffset.UtcNow tie across
            // back-to-back awaited calls - a small delay makes CreatedAt strictly increasing so this test can
            // assert oldest-first selection deterministically.
            await Task.Delay(50);
        }

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickListsByCreatedAt = new List<(Guid Id, DateTimeOffset CreatedAt)>();
        foreach (var pickListId in pickListIds)
        {
            var pickList = await pickListRepository.GetByIdAsync(pickListId);
            pickListsByCreatedAt.Add((pickListId, pickList!.CreatedAt));
        }

        var expectedOldestTwo = pickListsByCreatedAt.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).Take(2).Select(p => p.Id).ToList();

        var sender = provider.GetRequiredService<ISender>();
        var waveId = await sender.Send(new GenerateWaveCommand(WarehouseId, 2, WavePriority.Medium, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var wave = await waveRepository.GetByIdAsync(waveId);

        // The Wave itself has no ordering concept over its own Lines (Required Data - a plain owned
        // collection, no OrdinalPosition column) - only the *selected set* is the business rule under test
        // (the 2 oldest-created eligible Pick Lists), not the order EF happens to materialize the owned
        // WaveLine collection back in.
        wave!.Lines.Should().HaveCount(2);
        wave.Lines.Select(l => l.PickListId).Should().BeEquivalentTo(expectedOldestTwo);
    }

    [Fact]
    public async Task GenerateWave_Should_Throw_When_NoEligiblePickLists()
    {
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, []);

        var sender = provider.GetRequiredService<ISender>();
        var act = async () => await sender.Send(new GenerateWaveCommand(WarehouseId, 5, WavePriority.Medium, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_NO_ELIGIBLE_PICK_LISTS");
    }

    [Fact]
    public async Task CreateWave_Should_Throw_AlreadyAssigned_When_PickListInAnotherActiveWave()
    {
        var shipmentId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListId = await CreatePickListAsync(provider, shipmentId);

        var sender = provider.GetRequiredService<ISender>();
        await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = async () => await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_PICK_LIST_ALREADY_ASSIGNED");
    }

    [Fact]
    public async Task CreateWave_Should_Throw_WarehouseMismatch_When_PickListInDifferentWarehouse()
    {
        var shipmentId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListId = await CreatePickListAsync(provider, shipmentId);

        var sender = provider.GetRequiredService<ISender>();
        var act = async () => await sender.Send(new CreateWaveCommand(OtherWarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_PICK_LIST_WAREHOUSE_MISMATCH");
    }

    [Fact]
    public async Task CreateWave_Should_Throw_NotPending_When_PickListAlreadyStarted()
    {
        var shipmentId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListId = await CreatePickListAsync(provider, shipmentId);

        var sender = provider.GetRequiredService<ISender>();
        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;

        await sender.Send(
            new ConfirmPickListLineCommand(pickListId, lineId, null, pickList.Lines.First().ProductId, 1m, null, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = async () => await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_PICK_LIST_NOT_PENDING");
    }

    [Fact]
    public async Task Cancel_Should_LeaveMemberPickLists_Untouched()
    {
        var shipmentId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListId = await CreatePickListAsync(provider, shipmentId);

        var sender = provider.GetRequiredService<ISender>();
        var waveId = await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await sender.Send(new CancelWaveCommand(waveId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var wave = await waveRepository.GetByIdAsync(waveId);
        wave!.Status.Should().Be(WaveStatus.Cancelled);

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        pickList!.Status.Should().Be(PickListStatus.Pending);
    }

    [Fact]
    public async Task ChangePriority_Should_UpdatePriority_WhileNotTerminal()
    {
        var shipmentId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentId, WarehouseId)]);

        await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListId = await CreatePickListAsync(provider, shipmentId);

        var sender = provider.GetRequiredService<ISender>();
        var waveId = await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Low, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await sender.Send(new ChangeWavePriorityCommand(waveId, WavePriority.Urgent), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var wave = await waveRepository.GetByIdAsync(waveId);
        wave!.Priority.Should().Be(WavePriority.Urgent);
    }

    [Fact]
    public async Task GetConsolidatedLines_Should_GroupAcrossTwoShipments_ByProductAndBin()
    {
        var shipmentAId = Guid.NewGuid();
        var shipmentBId = Guid.NewGuid();
        var services = new ServiceCollection();
        var provider = RebuildWithShipments(services, [(shipmentAId, WarehouseId), (shipmentBId, WarehouseId)]);

        var binId = await SeedBinAsync("A-01-01-01", WarehouseId);
        var pickListAId = await CreatePickListAsync(provider, shipmentAId);
        var pickListBId = await CreatePickListAsync(provider, shipmentBId);

        var sender = provider.GetRequiredService<ISender>();
        var waveId = await sender.Send(new CreateWaveCommand(WarehouseId, [pickListAId, pickListBId], WavePriority.Medium, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var consolidated = await sender.Send(new GetWaveConsolidatedLinesQuery(waveId), CancellationToken.None);

        consolidated.Should().ContainSingle();
        var row = consolidated.First();
        row.ProductId.Should().Be(ProductId);
        row.SuggestedBinId.Should().Be(binId);
        row.TotalRequestedQuantity.Should().Be(20m);
        row.ContributingShipmentIds.Should().BeEquivalentTo([shipmentAId, shipmentBId]);
    }

    public void Dispose() => _dbFactory.Dispose();
}
