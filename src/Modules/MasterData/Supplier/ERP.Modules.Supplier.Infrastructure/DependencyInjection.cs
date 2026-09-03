using ERP.Modules.Supplier.Application.Suppliers.Queries.SearchSuppliers;
using ERP.Modules.Supplier.Infrastructure.Persistence;
using ERP.Modules.Supplier.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Supplier.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ISupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSupplierInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<SupplierDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, SupplierUnitOfWork>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<ISupplierSearchReadStore, SupplierSearchReadStore>();

        return services;
    }
}
