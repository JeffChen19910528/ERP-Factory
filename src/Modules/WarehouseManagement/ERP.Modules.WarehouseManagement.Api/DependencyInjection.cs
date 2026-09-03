using ERP.Modules.WarehouseManagement.Application;
using ERP.Modules.WarehouseManagement.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.WarehouseManagement.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddWarehouseManagementModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddWarehouseManagementApplication();
        services.AddWarehouseManagementInfrastructure(configuration);

        return services;
    }
}
