using ERP.Modules.Notification.Application;
using ERP.Modules.Notification.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Notification.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddNotificationApplication();
        services.AddNotificationInfrastructure(configuration);

        return services;
    }
}
