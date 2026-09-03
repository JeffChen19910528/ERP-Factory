using ERP.Modules.Attachment.Application.Storage;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.Modules.Attachment.Infrastructure.Persistence;
using ERP.Modules.Attachment.Infrastructure.Persistence.Repositories;
using ERP.Modules.Attachment.Infrastructure.Security;
using ERP.Modules.Attachment.Infrastructure.Storage;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Attachment.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAttachmentInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AttachmentDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Attachment") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "attachment")));

        services.AddScoped<IUnitOfWork, AttachmentUnitOfWork>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();

        services.Configure<AttachmentStorageOptions>(configuration.GetSection(AttachmentStorageOptions.SectionName));
        services.AddScoped<IAttachmentFileStorage, LocalAttachmentFileStorage>();
        services.AddScoped<IAttachmentVirusScanner, NoOpAttachmentVirusScanner>();

        return services;
    }
}
