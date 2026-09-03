using ERP.Modules.Product.Application;
using ERP.Modules.Product.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Product.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddProductModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProductApplication();
        services.AddProductInfrastructure(configuration);

        return services;
    }
}
