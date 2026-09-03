using ERP.Modules.Currency.Application.Currencies.Queries.SearchCurrencies;
using ERP.Modules.Currency.Infrastructure.Persistence;
using ERP.Modules.Currency.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Currency.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ICurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCurrencyInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CurrencyDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, CurrencyUnitOfWork>();
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<ICurrencySearchReadStore, CurrencySearchReadStore>();

        return services;
    }
}
