using ERP.Modules.Product.Application.Products.Queries.SearchProducts;
using ERP.Modules.Product.Infrastructure.Persistence;
using ERP.Modules.Product.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Product.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IProductRepository = global::ERP.Modules.Product.Domain.Products.IProductRepository;

namespace ERP.Modules.Product.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddProductInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ProductDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, ProductUnitOfWork>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductSearchReadStore, ProductSearchReadStore>();

        return services;
    }
}
