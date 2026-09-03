using ERP.Modules.Organization.Application;
using ERP.Modules.Organization.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Organization.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddOrganizationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOrganizationApplication();
        services.AddOrganizationInfrastructure(configuration);

        return services;
    }
}
