using ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.SearchDashboardDefinitions;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Dashboard.Infrastructure.Persistence;
using ERP.Modules.Dashboard.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Dashboard.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Dashboard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDashboardInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<DashboardDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Dashboard") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "dashboard")));

        services.AddScoped<IUnitOfWork, DashboardUnitOfWork>();
        services.AddScoped<IDashboardDefinitionRepository, DashboardDefinitionRepository>();
        services.AddScoped<IDashboardDefinitionSearchReadStore, DashboardDefinitionSearchReadStore>();

        return services;
    }
}
