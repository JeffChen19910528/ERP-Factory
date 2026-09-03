using ERP.Modules.Tax.Application.TaxProfiles.Queries.SearchTaxProfiles;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.Modules.Tax.Infrastructure.Persistence;
using ERP.Modules.Tax.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Tax.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Tax.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTaxInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TaxDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, TaxUnitOfWork>();
        services.AddScoped<ITaxProfileRepository, TaxProfileRepository>();
        services.AddScoped<ITaxProfileSearchReadStore, TaxProfileSearchReadStore>();

        return services;
    }
}
