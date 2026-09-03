using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;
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

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Picking;

/// <summary>
/// Proves the cross-module event subscription actually works end-to-end, mirroring
/// PutAwayRfScanIntegrationTests exactly: publishes a real RfScanCommandDispatched notification through a
/// real MediatR pipeline (scanning WarehouseManagement.Application's own assembly, exactly as
/// AddWarehouseManagementApplication does at Host startup) and asserts PickRfScanConfirmationHandler picked
/// it up and correctly re-dispatched to ConfirmPickListLineCommand.
/// </summary>
public class PickRfScanIntegrationTests : IDisposable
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
        services.AddSingleton<IBinSearchReadStore>(sp => new BinSearchReadStore(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskHistoryWriter>(sp => new WarehouseTaskHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Wave Picking's own WaveRfScanConfirmationHandler subscribes to the same shared
        // RfScanCommandDispatched notification and must resolve even though this test suite only exercises
        // Picking - exactly like a real Host's shared DI container would register every module's own
        // handlers together (mirrors PutAwayRfScanIntegrationTests' own identical accommodation).
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.WaveRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Cross Dock's own CrossDockRfScanConfirmationHandler subscribes to the same shared
        // RfScanCommandDispatched notification and must resolve even though this test suite only exercises
        // Picking - same reasoning as the IWaveRepository registration above.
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

    private async Task<(Guid PickListId, Guid LineId, Guid BinId)> SeedAndCreateAsync(IServiceProvider provider, Guid shipmentId)
    {
        var binRepository = provider.GetRequiredService<IBinRepository>();
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Picking, null, null, null, ActorId);
        binRepository.Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var sender = provider.GetRequiredService<ISender>();
        var pickListId = await sender.Send(new CreatePickListCommand(shipmentId, PickingStrategy.Directed, null, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var lineId = pickList!.Lines.First().Id;

        return (pickListId, lineId, bin.Id);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithValueField_Should_ConfirmBin()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var (pickListId, lineId, binId) = await SeedAndCreateAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PickListLine", lineId,
                "A-01-01-01", "Code128", new Dictionary<string, string> { ["Value"] = "A-01-01-01" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var line = pickList!.Lines.First(l => l.Id == lineId);

        line.ConfirmedBinId.Should().Be(binId);
        line.LineStatus.Should().NotBe(PickListLineStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithGtinField_Should_ConfirmItem_WithDefaultQuantityOfOne()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var (pickListId, lineId, _) = await SeedAndCreateAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PickListLine", lineId,
                "0100012345678905" + "10LOT-1", "Gs1",
                new Dictionary<string, string> { ["GTIN"] = "00012345678905", ["BatchOrLot"] = "LOT-1" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var line = pickList!.Lines.First(l => l.Id == lineId);

        line.PickedQuantity.Should().Be(1m);
        line.ConfirmedLotNumber.Should().Be("LOT-1");
        line.LineStatus.Should().NotBe(PickListLineStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithGtinAndQuantityField_Should_UseScannedQuantity()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var (pickListId, lineId, _) = await SeedAndCreateAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PickListLine", lineId,
                "0100012345678905" + "10LOT-1" + "305", "Gs1",
                new Dictionary<string, string> { ["GTIN"] = "00012345678905", ["BatchOrLot"] = "LOT-1", ["Quantity"] = "5" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var line = pickList!.Lines.First(l => l.Id == lineId);

        line.PickedQuantity.Should().Be(5m);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithDifferentTargetEntityType_Should_BeIgnored()
    {
        var shipmentId = Guid.NewGuid();
        var provider = BuildServiceProvider(shipmentId);
        var (pickListId, lineId, _) = await SeedAndCreateAsync(provider, shipmentId);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "Purchase.GoodsReceipt", Guid.NewGuid(),
                "SOME-VALUE", "Code128", new Dictionary<string, string> { ["Value"] = "SOME-VALUE" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var pickListRepository = provider.GetRequiredService<IPickListRepository>();
        var pickList = await pickListRepository.GetByIdAsync(pickListId);
        var line = pickList!.Lines.First(l => l.Id == lineId);

        line.ConfirmedBinId.Should().BeNull();
        line.PickedQuantity.Should().Be(0);
    }

    public void Dispose() => _dbFactory.Dispose();
}
