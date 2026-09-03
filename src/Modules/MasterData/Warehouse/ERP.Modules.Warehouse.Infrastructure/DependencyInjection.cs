using ERP.Modules.Warehouse.Application.Warehouses.Queries.SearchWarehouses;
using ERP.Modules.Warehouse.Infrastructure.Persistence;
using ERP.Modules.Warehouse.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Warehouse.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IWarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWarehouseInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WarehouseDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, WarehouseUnitOfWork>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IWarehouseSearchReadStore, WarehouseSearchReadStore>();

        return services;
    }
}
