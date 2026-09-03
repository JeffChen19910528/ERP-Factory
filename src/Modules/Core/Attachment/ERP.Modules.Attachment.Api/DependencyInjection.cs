using ERP.Modules.Attachment.Application;
using ERP.Modules.Attachment.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Attachment.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddAttachmentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAttachmentApplication();
        services.AddAttachmentInfrastructure(configuration);

        return services;
    }
}
