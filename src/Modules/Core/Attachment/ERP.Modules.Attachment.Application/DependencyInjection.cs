using System.Reflection;
using ERP.BuildingBlocks.Application;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Attachment.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAttachmentApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
