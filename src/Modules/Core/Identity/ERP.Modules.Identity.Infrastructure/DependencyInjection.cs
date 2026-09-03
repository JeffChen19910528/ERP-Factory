using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Application.Users.Queries.SearchUsers;
using ERP.Modules.Identity.Domain.Tenants;
using ERP.Modules.Identity.Domain.Users;
using ERP.Modules.Identity.Infrastructure.Persistence;
using ERP.Modules.Identity.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Identity.Infrastructure.Persistence.Repositories;
using ERP.Modules.Identity.Infrastructure.Security;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Identity") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "identity")));

        services.AddScoped<IUnitOfWork, IdentityUnitOfWork>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserSearchReadStore, UserSearchReadStore>();

        services.Configure<Argon2idOptions>(configuration.GetSection(Argon2idOptions.SectionName));
        services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();
        services.AddScoped<IAuthTokenIssuer, AuthTokenIssuer>();

        services.Configure<AccountLockoutOptions>(configuration.GetSection(AccountLockoutOptions.SectionName));

        services.AddHttpClient<IUserPermissionResolver, HttpUserPermissionResolver>((provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
