using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.RfDevice;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CreateCrossDockTask;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using CrossDockTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTaskStatus;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.CrossDock;

/// <summary>
/// Proves the cross-module event subscription actually works end-to-end: publishes a real
/// RfScanCommandDispatched notification through a real MediatR pipeline (scanning
/// WarehouseManagement.Application's own assembly, exactly as AddWarehouseManagementApplication does at Host
/// startup) and asserts CrossDockRfScanConfirmationHandler picked it up and correctly re-dispatched -
/// including the Business-Rule-11 Source-vs-Destination Bin routing this sprint's own scan handler adds.
/// </summary>
public class CrossDockRfScanIntegrationTests : IDisposable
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
            cfg.RegisterServicesFromAssembly(typeof(CreateCrossDockTaskCommand).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddSingleton(_dbFactory.Context);
        services.AddSingleton<IBinRepository>(sp => new BinRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskRepository>(sp => new WarehouseTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<ICrossDockTaskRepository>(sp => new CrossDockTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<IWarehouseTaskHistoryWriter>(sp => new WarehouseTaskHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<ICrossDockHistoryWriter>(sp => new CrossDockHistoryStore(sp.GetRequiredService<WarehouseManagementDbContext>()));

        // Every other module's own RfScanCommandDispatched subscriber must also resolve, exactly like a real
        // Host's shared DI container would register every module's own handlers together (mirrors
        // PutAwayRfScanIntegrationTests'/WaveRfScanIntegrationTests' own identical registrations).
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.PutAwayTaskRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.PickListRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));
        services.AddSingleton<ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository>(
            sp => new ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories.WaveRepository(sp.GetRequiredService<WarehouseManagementDbContext>()));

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

    private async Task<(Guid CrossDockTaskId, Guid SourceBinId, Guid DestinationBinId)> SeedAndCreateAsync(IServiceProvider provider)
    {
        var binRepository = provider.GetRequiredService<IBinRepository>();
        var sourceBin = Bin.Create(TenantId, CompanyId, WarehouseId, "R-01-01-01", "A", "01", "01", "01", BinType.Receiving, null, null, null, ActorId);
        var destinationBin = Bin.Create(TenantId, CompanyId, WarehouseId, "S-01-01-01", "A", "02", "01", "01", BinType.Staging, null, null, null, ActorId);
        binRepository.Add(sourceBin);
        binRepository.Add(destinationBin);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var sender = provider.GetRequiredService<ISender>();
        var crossDockTaskId = await sender.Send(
            new CreateCrossDockTaskCommand(
                WarehouseId, ProductId, 10m, sourceBin.Id, destinationBin.Id, "LOT-1", null, null, null, null, null, null, null),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        return (crossDockTaskId, sourceBin.Id, destinationBin.Id);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithValueField_MatchingSource_Should_ConfirmSourceBin()
    {
        var provider = BuildServiceProvider();
        var (crossDockTaskId, _, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.CrossDockTask", crossDockTaskId,
                "R-01-01-01", "Code128", new Dictionary<string, string> { ["Value"] = "R-01-01-01" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var crossDockTaskRepository = provider.GetRequiredService<ICrossDockTaskRepository>();
        var task = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId);

        task!.IsSourceBinConfirmed.Should().BeTrue();
        task.Status.Should().NotBe(CrossDockTaskStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithValueField_MatchingDestination_Should_ConfirmDestinationBin()
    {
        var provider = BuildServiceProvider();
        var (crossDockTaskId, _, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.CrossDockTask", crossDockTaskId,
                "S-01-01-01", "Code128", new Dictionary<string, string> { ["Value"] = "S-01-01-01" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var crossDockTaskRepository = provider.GetRequiredService<ICrossDockTaskRepository>();
        var task = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId);

        task!.IsDestinationBinConfirmed.Should().BeTrue();
        task.Status.Should().NotBe(CrossDockTaskStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithGtinField_Should_ConfirmItem()
    {
        var provider = BuildServiceProvider();
        var (crossDockTaskId, _, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "WarehouseManagement.CrossDockTask", crossDockTaskId,
                "0100012345678905" + "10LOT-1", "Gs1",
                new Dictionary<string, string> { ["GTIN"] = "00012345678905", ["BatchOrLot"] = "LOT-1" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var crossDockTaskRepository = provider.GetRequiredService<ICrossDockTaskRepository>();
        var task = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId);

        task!.IsItemConfirmed.Should().BeTrue();
        task.Status.Should().NotBe(CrossDockTaskStatus.Exception);
    }

    [Fact]
    public async Task RfScanCommandDispatched_WithDifferentTargetEntityType_Should_BeIgnored()
    {
        var provider = BuildServiceProvider();
        var (crossDockTaskId, _, _) = await SeedAndCreateAsync(provider);

        var publisher = provider.GetRequiredService<IPublisher>();
        await publisher.Publish(
            new RfScanCommandDispatched(
                Guid.NewGuid(), TenantId, CompanyId, DeviceId, SessionId, "Purchase.GoodsReceipt", Guid.NewGuid(),
                "SOME-VALUE", "Code128", new Dictionary<string, string> { ["Value"] = "SOME-VALUE" }),
            CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var crossDockTaskRepository = provider.GetRequiredService<ICrossDockTaskRepository>();
        var task = await crossDockTaskRepository.GetByIdAsync(crossDockTaskId);

        task!.IsSourceBinConfirmed.Should().BeFalse();
        task.IsDestinationBinConfirmed.Should().BeFalse();
        task.IsItemConfirmed.Should().BeFalse();
    }

    public void Dispose() => _dbFactory.Dispose();
}
