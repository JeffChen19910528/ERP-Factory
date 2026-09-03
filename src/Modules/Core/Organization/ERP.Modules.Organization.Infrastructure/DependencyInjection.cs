using ERP.Modules.Organization.Application.Companies.Queries.SearchCompanies;
using ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentsByCompany;
using ERP.Modules.Organization.Domain.Companies;
using ERP.Modules.Organization.Domain.Departments;
using ERP.Modules.Organization.Infrastructure.Persistence;
using ERP.Modules.Organization.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Organization.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Organization.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrganizationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<OrganizationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Organization") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "organization")));

        services.AddScoped<IUnitOfWork, OrganizationUnitOfWork>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<ICompanySearchReadStore, CompanySearchReadStore>();
        services.AddScoped<IDepartmentReadStore, DepartmentReadStore>();

        return services;
    }
}
