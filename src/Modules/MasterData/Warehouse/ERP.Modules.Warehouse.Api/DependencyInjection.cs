using ERP.Modules.Warehouse.Application;
using ERP.Modules.Warehouse.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Warehouse.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddWarehouseModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddWarehouseApplication();
        services.AddWarehouseInfrastructure(configuration);

        return services;
    }
}
