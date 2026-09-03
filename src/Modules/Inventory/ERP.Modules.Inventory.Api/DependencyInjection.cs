using ERP.Modules.Inventory.Application;
using ERP.Modules.Inventory.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Inventory.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInventoryApplication();
        services.AddInventoryInfrastructure(configuration);

        return services;
    }
}
