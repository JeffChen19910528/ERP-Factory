using ERP.Modules.Workflow.Application;
using ERP.Modules.Workflow.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Workflow.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddWorkflowModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddWorkflowApplication();
        services.AddWorkflowInfrastructure(configuration);

        return services;
    }
}
