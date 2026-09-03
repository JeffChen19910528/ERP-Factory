using ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;
using ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;
using ERP.Modules.Permission.Domain.Catalog;
using ERP.Modules.Permission.Domain.Roles;
using ERP.Modules.Permission.Infrastructure.Persistence;
using ERP.Modules.Permission.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Permission.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Permission.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPermissionInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PermissionDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Permission") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "permission")));

        services.AddScoped<IUnitOfWork, PermissionUnitOfWork>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IPermissionDefinitionRepository, PermissionDefinitionRepository>();
        services.AddScoped<IRoleSearchReadStore, RoleSearchReadStore>();
        services.AddScoped<IPermissionCatalogReadStore, PermissionCatalogReadStore>();

        return services;
    }
}
