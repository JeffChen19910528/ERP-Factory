using ERP.Modules.Currency.Application;
using ERP.Modules.Currency.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Currency.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddCurrencyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCurrencyApplication();
        services.AddCurrencyInfrastructure(configuration);

        return services;
    }
}
