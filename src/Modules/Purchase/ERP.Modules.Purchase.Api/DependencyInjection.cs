using ERP.Modules.Purchase.Application;
using ERP.Modules.Purchase.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Purchase.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchaseModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPurchaseApplication();
        services.AddPurchaseInfrastructure(configuration);

        return services;
    }
}
