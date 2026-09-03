using ERP.Modules.Permission.Application;
using ERP.Modules.Permission.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Permission.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPermissionModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPermissionApplication();
        services.AddPermissionInfrastructure(configuration);

        return services;
    }
}
