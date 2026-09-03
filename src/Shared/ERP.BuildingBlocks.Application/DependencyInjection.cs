using ERP.BuildingBlocks.Application.Behaviors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the standard CQRS pipeline (Logging -> Validation -> Audit) ahead of each module's handler.
    /// Order matters: log everything, reject invalid requests before they run, then audit only what succeeded.
    /// Call from each module's own services.AddMediatR(cfg => { cfg.RegisterServicesFromAssembly(...); cfg.AddSharedApplicationPipeline(); }).
    /// </summary>
    public static MediatRServiceConfiguration AddSharedApplicationPipeline(this MediatRServiceConfiguration configuration)
    {
        configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
        configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        configuration.AddOpenBehavior(typeof(AuditBehavior<,>));

        return configuration;
    }
}
