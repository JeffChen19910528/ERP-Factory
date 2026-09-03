using ERP.Modules.Barcode.Application;
using ERP.Modules.Barcode.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Barcode.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddBarcodeModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddBarcodeApplication();
        services.AddBarcodeInfrastructure(configuration);

        return services;
    }
}
