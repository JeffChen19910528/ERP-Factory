using ERP.Modules.Finance.Application;
using ERP.Modules.Finance.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Finance.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFinanceApplication();
        services.AddFinanceInfrastructure(configuration);

        return services;
    }
}
