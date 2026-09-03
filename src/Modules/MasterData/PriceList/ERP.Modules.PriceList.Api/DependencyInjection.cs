using ERP.Modules.PriceList.Application;
using ERP.Modules.PriceList.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.PriceList.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPriceListModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPriceListApplication();
        services.AddPriceListInfrastructure(configuration);

        return services;
    }
}
