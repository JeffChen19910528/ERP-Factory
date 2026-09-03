using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.RuleEngine.Application.Evaluation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.RuleEngine.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddRuleEngineApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddSingleton<IRuleEvaluationEngine, RuleEvaluationEngine>();

        return services;
    }
}
