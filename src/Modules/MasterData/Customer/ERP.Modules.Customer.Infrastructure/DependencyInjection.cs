using ERP.Modules.Customer.Application.Customers.Queries.SearchCustomers;
using ERP.Modules.Customer.Infrastructure.Persistence;
using ERP.Modules.Customer.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Customer.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ICustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CustomerDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("MasterData") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master")));

        services.AddScoped<IUnitOfWork, CustomerUnitOfWork>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerSearchReadStore, CustomerSearchReadStore>();

        return services;
    }
}
