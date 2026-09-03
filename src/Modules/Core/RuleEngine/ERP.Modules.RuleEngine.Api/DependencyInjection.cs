using ERP.Modules.RuleEngine.Application;
using ERP.Modules.RuleEngine.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.RuleEngine.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddRuleEngineModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRuleEngineApplication();
        services.AddRuleEngineInfrastructure(configuration);

        return services;
    }
}
