using ERP.Modules.PriceList.Application.PriceLists.Queries.SearchPriceLists;
using ERP.Modules.PriceList.Infrastructure.Persistence;
using ERP.Modules.PriceList.Infrastructure.Persistence.ReadStores;
using ERP.Modules.PriceList.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IPriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPriceListInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PriceListDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, PriceListUnitOfWork>();
        services.AddScoped<IPriceListRepository, PriceListRepository>();
        services.AddScoped<IPriceListSearchReadStore, PriceListSearchReadStore>();

        return services;
    }
}
