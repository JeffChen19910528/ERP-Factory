using ERP.Modules.Supplier.Application;
using ERP.Modules.Supplier.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Supplier.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddSupplierModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSupplierApplication();
        services.AddSupplierInfrastructure(configuration);

        return services;
    }
}
