using ERP.Modules.RfDevice.Application;
using ERP.Modules.RfDevice.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.RfDevice.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddRfDeviceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRfDeviceApplication();
        services.AddRfDeviceInfrastructure(configuration);

        return services;
    }
}
