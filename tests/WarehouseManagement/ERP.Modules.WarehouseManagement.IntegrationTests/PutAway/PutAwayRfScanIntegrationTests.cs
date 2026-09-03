using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CreatePutAwayTask;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.PutAway;

/// <summary>
/// Proves the cross-module event subscription actually works end-to-end: publishes a real
/// RfScanCommandDispatched notification (the shared BuildingBlocks contract RF Device Foundation publishes)
/// through a real MediatR pipeline (scanning WarehouseManagement.Application's own assembly, exactly as
/// AddWarehouseManagementApplication does at Host startup) and asserts PutAwayRfScanConfirmationHandler
/// picked it up and correctly re-dispatched to ConfirmPutAwayBinCommand / ConfirmPutAwayItemCommand.
/// </summary>
public class PutAwayRfScanIntegrationTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();

    private IServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(CreatePutAwayTaskCommand).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddSingleton(_dbFactory.Context);
        services.AddSingleton<IBinRepository>(sp => new BinRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskRepository>(sp => new WarehouseTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IPutAwayTaskRepository>(sp => new PutAwayTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IBinSearchReadStore>(sp => new BinSearchReadStore(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Picking's own PickRfScanConfirmationHandler subscribes to the same shared RfScanCommandDispatched
        // notification from the same Application assembly MediatR scans here - it must resolve even though
        // this test suite only exercises Put-away, exactly like a real Host's shared DI container would
        // register every module's own handlers together (see PickRfScanIntegrationTests for Picking's own
        // equivalent coverage).
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.PickListRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskHistoryWriter>(sp => new WarehouseTaskHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Same reasoning as the IPickListRepository registration above - Wave Picking's own
        // WaveRfScanConfirmationHandler subscribes to the same shared RfScanCommandDispatched notification
        // and must resolve even though this test suite only exercises Put-away.
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.WaveRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Cross Dock's own CrossDockRfScanConfirmationHandler subscribes to the same shared
        // RfScanCommandDispatched notification and must resolve even though this test suite only exercises
        // Put-away - same reasoning as the IWaveRepository registration above.
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.CrossDockTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));

        services.AddSingleton<IUnitOfWork>(sp => new WarehouseManagementUnitOfWork(sp.GetRequiredService<WarehouseManagementDbContext>(), sp.GetRequiredService<IPublisher>()));

        var warehouseMock = new Mock<IWarehouseValidationService>();
        warehouseMock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        services.AddSingleton(warehouseMock.Object);

        var productMock = new Mock<IProductValidationService>();
        productMock.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true));
        services.AddSingleton(productMock.Object);

        services.AddSingleton<ICurrentUserContext>(new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        return services.BuildServiceProvider();
    }

    private async Task<(Guid PutAwayTaskId, Guid BinId)> SeedAndCreateAsync(IServiceProvider provider)
    {
        var binRepository = provider.GetRequiredService<IBinRepository>();
        var bin = Bin.Create(TenantId, CompanyId, WarehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, null, null, null, ActorId);
        binRepository.Add(bin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var sender = provider.GetRequiredService<ISender>();
        var putAwayTaskId = await sender.Send(
            new CreatePutAwayTaskCommand(
                WarehouseId, ProductId, 10m, "LOT-1", null, null, PutAwayStrategy.NearestEmptyBin, null, null,
                WarehouseTaskPriority.Medium, null, null, null),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        return (putAwayTaskId, bin.Id);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithValueField_Should_ConfirmBin()
    {
        var provider = BuildServiceProvider();
        var (putAwayTaskId, binId) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PutAwayTask", putAwayTaskId,
                "A-01-01-01", "Code128", new Dictionary<string, string> { ["Value"] = "A-01-01-01" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var putAwayTaskRepository = provider.GetRequiredService<IPutAwayTaskRepository>();
        var task = await putAwayTaskRepository.GetByIdAsync(putAwayTaskId);

        task!.ConfirmedBinId.Should().Be(binId);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithGtinField_Should_ConfirmItem()
    {
        var provider = BuildServiceProvider();
        var (putAwayTaskId, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.PutAwayTask", putAwayTaskId,
                "0100012345678905" + "10LOT-1", "Gs1",
                new Dictionary<string, string> { ["GTIN"] = "00012345678905", ["BatchOrLot"] = "LOT-1" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var putAwayTaskRepository = provider.GetRequiredService<IPutAwayTaskRepository>();
        var task = await putAwayTaskRepository.GetByIdAsync(putAwayTaskId);

        task!.IsItemConfirmed.Should().BeTrue();
        task.Status.Should().NotBe(PutAwayTaskStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithDifferentTargetEntityType_Should_BeIgnored()
    {
        var provider = BuildServiceProvider();
        var (putAwayTaskId, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "Purchase.GoodsReceipt", Guid.NewGuid(),
                "SOME-VALUE", "Code128", new Dictionary<string, string> { ["Value"] = "SOME-VALUE" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var putAwayTaskRepository = provider.GetRequiredService<IPutAwayTaskRepository>();
        var task = await putAwayTaskRepository.GetByIdAsync(putAwayTaskId);

        task!.ConfirmedBinId.Should().BeNull();
        task.IsItemConfirmed.Should().BeFalse();
    }

    public void Dispose() => _dbFactory.Dispose();
}
