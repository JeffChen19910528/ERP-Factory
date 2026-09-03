using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.Modules.Audit.Infrastructure.Persistence;
using ERP.Modules.Audit.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Audit.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Audit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAuditInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AuditDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Audit") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "audit")));

        services.AddScoped<IUnitOfWork, AuditUnitOfWork>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IAuditLogSearchReadStore, AuditLogSearchReadStore>();

        return services;
    }
}
