using ERP.Modules.Customer.Application;
using ERP.Modules.Customer.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Customer.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCustomerApplication();
        services.AddCustomerInfrastructure(configuration);

        return services;
    }
}
