using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;
using ERP.Modules.WarehouseManagement.Application.Waves.Commands.CreateWave;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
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
/// Proves the cross-module event subscription actually works end-to-end, mirroring PickRfScanIntegrationTests
/// exactly: publishes a real RfScanCommandDispatched notification through a real MediatR pipeline (scanning
/// WarehouseManagement.Application's own assembly, exactly as AddWarehouseManagementApplication does at Host
/// startup) and asserts WaveRfScanConfirmationHandler picked it up and correctly re-dispatched to
/// ReleaseWaveCommand.
/// </summary>
public class WaveRfScanIntegrationTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();

    private IServiceProvider BuildServiceProvider(Guid shipmentId)
    {
        var services = new ServiceCollection();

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

        // Cross Dock's own CrossDockRfScanConfirmationHandler subscribes to the same shared
        // RfScanCommandDispatched notification and must resolve even though this test suite only exercises
        // Wave Picking - exactly like a real Host's shared DI container would register every module's own
        // handlers together.
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.CrossDockTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));

        services.AddSingleton<IUnitOfWork>(sp => new WarehouseManagementUnitOfWork(sp.GetRequiredService<WarehouseManagementDbContext>(), sp.GetRequiredService<IPublisher>()));

        var shipmentReadMock = new Mock<IShipmentReadService>();
        shipmentReadMock.Setup(s => s.GetShipmentAsync(shipmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ShipmentReadResult(shipmentId, WarehouseId, "Picking", [new ShipmentLineReadResult(Guid.NewGuid(), ProductId, 10m)]));
        services.AddSingleton(shipmentReadMock.Object);

        services.AddSingleton<ICurrentUserContext>(new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        return services.BuildServiceProvider();
    }

    private async Task<Guid> SeedAndCreateWaveAsync(IServiceProvider provider, Guid shipmentId)
    {
        var binRepository = provider.GetRequiredService<IBinRepository>();
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Picking, null, null, null, ActorId);
        binRepository.Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var sender = provider.GetRequiredService<ISender>();
        var pickListId = await sender.Send(new CreatePickListCommand(shipmentId, PickingStrategy.Directed, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveId = await sender.Send(new CreateWaveCommand(WarehouseId, [pickListId], WavePriority.Medium, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        return waveId;
    }

    [Fact]
    public async Task RfScanCommandDispatched_ForWaveTargetEntityType_Should_ReleaseDraftWave()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var waveId = await SeedAndCreateWaveAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.Wave", waveId,
                "WAVE-LABEL", "Code128", new Dictionary<string, string> { ["Value"] = "WAVE-LABEL" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var wave = await waveRepository.GetByIdAsync(waveId);

        wave!.Status.Should().Be(WaveStatus.Released);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithDifferentTargetEntityType_Should_BeIgnored()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var waveId = await SeedAndCreateWaveAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PickListLine", Guid.NewGuid(),
                "SOME-VALUE", "Code128", new Dictionary<string, string> { ["Value"] = "SOME-VALUE" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var waveRepository = provider.GetRequiredService<IWaveRepository>();
        var wave = await waveRepository.GetByIdAsync(waveId);

        wave!.Status.Should().Be(WaveStatus.Draft);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithUnknownWaveId_Should_BeIgnored()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        await SeedAndCreateWaveAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        var act = async () => await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.Wave", Guid.NewGuid(),
                "WAVE-LABEL", "Code128", new Dictionary<string, string> { ["Value"] = "WAVE-LABEL" }),
            CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    public void Dispose() => _dbFactory.Dispose();
}
