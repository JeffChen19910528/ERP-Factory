using ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.SearchRuleDefinitions;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.Modules.RuleEngine.Infrastructure.Persistence;
using ERP.Modules.RuleEngine.Infrastructure.Persistence.ReadStores;
using ERP.Modules.RuleEngine.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.RuleEngine.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRuleEngineInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<RuleEngineDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("RuleEngine") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "ruleengine")));

        services.AddScoped<IUnitOfWork, RuleEngineUnitOfWork>();
        services.AddScoped<IRuleDefinitionRepository, RuleDefinitionRepository>();
        services.AddScoped<IRuleDefinitionSearchReadStore, RuleDefinitionSearchReadStore>();

        return services;
    }
}
