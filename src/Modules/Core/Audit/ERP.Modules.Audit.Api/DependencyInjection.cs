using ERP.Modules.Audit.Application;
using ERP.Modules.Audit.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Audit.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuditApplication();
        services.AddAuditInfrastructure(configuration);

        return services;
    }
}
