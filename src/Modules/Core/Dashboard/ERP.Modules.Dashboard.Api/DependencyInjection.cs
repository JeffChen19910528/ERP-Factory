using ERP.Modules.Dashboard.Application;
using ERP.Modules.Dashboard.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Dashboard.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddDashboardModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDashboardApplication();
        services.AddDashboardInfrastructure(configuration);

        return services;
    }
}
