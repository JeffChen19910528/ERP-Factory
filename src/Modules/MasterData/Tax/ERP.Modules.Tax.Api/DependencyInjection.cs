using ERP.Modules.Tax.Application;
using ERP.Modules.Tax.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Tax.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTaxApplication();
        services.AddTaxInfrastructure(configuration);

        return services;
    }
}
