using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.SearchCrossDockTasks;
using ERP.Modules.WarehouseManagement.Application.Picking.Queries.SearchPickLists;
using ERP.Modules.WarehouseManagement.Application.PutAway.Queries.SearchPutAwayTasks;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.SearchWarehouseTasks;
using ERP.Modules.WarehouseManagement.Infrastructure.ExternalServices;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.SearchWaves;

namespace ERP.Modules.WarehouseManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWarehouseManagementInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WarehouseManagementDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("WarehouseManagement") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "warehouse_management")));

        services.AddScoped<IUnitOfWork, WarehouseManagementUnitOfWork>();

        services.AddScoped<IBinRepository, BinRepository>();
        services.AddScoped<IBinSearchReadStore, BinSearchReadStore>();

        services.AddScoped<IWarehouseTaskRepository, WarehouseTaskRepository>();
        services.AddScoped<IWarehouseTaskSearchReadStore, WarehouseTaskSearchReadStore>();
        services.AddScoped<WarehouseTaskHistoryStore>();
        services.AddScoped<IWarehouseTaskHistoryWriter>(sp => sp.GetRequiredService<WarehouseTaskHistoryStore>());
        services.AddScoped<IWarehouseTaskHistoryReadStore>(sp => sp.GetRequiredService<WarehouseTaskHistoryStore>());

        services.AddScoped<IPutAwayTaskRepository, PutAwayTaskRepository>();
        services.AddScoped<IPutAwayTaskSearchReadStore, PutAwayTaskSearchReadStore>();

        services.AddScoped<IPickListRepository, PickListRepository>();
        services.AddScoped<IPickListSearchReadStore, PickListSearchReadStore>();

        services.AddScoped<IWaveRepository, WaveRepository>();
        services.AddScoped<IWaveSearchReadStore, WaveSearchReadStore>();
        services.AddScoped<WaveHistoryStore>();
        services.AddScoped<IWaveHistoryWriter>(sp => sp.GetRequiredService<WaveHistoryStore>());
        services.AddScoped<IWaveHistoryReadStore>(sp => sp.GetRequiredService<WaveHistoryStore>());

        services.AddScoped<ICrossDockTaskRepository, CrossDockTaskRepository>();
        services.AddScoped<ICrossDockTaskSearchReadStore, CrossDockTaskSearchReadStore>();
        services.AddScoped<CrossDockHistoryStore>();
        services.AddScoped<ICrossDockHistoryWriter>(sp => sp.GetRequiredService<CrossDockHistoryStore>());
        services.AddScoped<ICrossDockHistoryReadStore>(sp => sp.GetRequiredService<CrossDockHistoryStore>());

        // Named explicitly: AddHttpClient<TClient,TImpl> keys registrations by type name only (ignoring
        // namespace), and Purchase/Sales/Inventory already register their own same-named
        // IWarehouseValidationService port - an unqualified call here would collide with those at host
        // startup (the same class of bug Inventory's own Infrastructure/DependencyInjection.cs documents).
        services.AddHttpClient<IWarehouseValidationService, HttpWarehouseValidationService>(
            "WarehouseManagement.IWarehouseValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        services.AddHttpClient<IProductValidationService, HttpProductValidationService>(
            "WarehouseManagement.IProductValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        services.AddHttpClient<IShipmentReadService, HttpShipmentReadService>(
            "WarehouseManagement.IShipmentReadService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        services.AddHttpClient<IShipmentPickingService, HttpShipmentPickingService>(
            "WarehouseManagement.IShipmentPickingService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        return services;
    }
}
