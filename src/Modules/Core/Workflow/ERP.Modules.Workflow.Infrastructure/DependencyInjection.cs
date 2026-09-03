using ERP.Modules.Workflow.Domain.Definitions;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.Modules.Workflow.Infrastructure.Persistence;
using ERP.Modules.Workflow.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Workflow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddWorkflowInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WorkflowDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Workflow") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "workflow")));

        services.AddScoped<IUnitOfWork, WorkflowUnitOfWork>();
        services.AddScoped<IWorkflowDefinitionRepository, WorkflowDefinitionRepository>();
        services.AddScoped<IWorkflowInstanceRepository, WorkflowInstanceRepository>();

        return services;
    }
}
