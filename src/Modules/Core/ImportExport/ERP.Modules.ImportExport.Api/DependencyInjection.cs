using ERP.Modules.ImportExport.Application;
using ERP.Modules.ImportExport.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.ImportExport.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddImportExportModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddImportExportApplication();
        services.AddImportExportInfrastructure(configuration);

        return services;
    }
}
