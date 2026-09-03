using ERP.Modules.Barcode.Application.Definitions.Queries.SearchBarcodeDefinitions;
using ERP.Modules.Barcode.Application.Templates.Queries.SearchBarcodeTemplates;
using ERP.Modules.Barcode.Infrastructure.Persistence;
using ERP.Modules.Barcode.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IBarcodeDefinitionRepository = global::ERP.Modules.Barcode.Domain.Definitions.IBarcodeDefinitionRepository;
using IBarcodeTemplateRepository = global::ERP.Modules.Barcode.Domain.Templates.IBarcodeTemplateRepository;

namespace ERP.Modules.Barcode.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBarcodeInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BarcodeDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Barcode") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "barcode")));

        services.AddScoped<IUnitOfWork, BarcodeUnitOfWork>();

        services.AddScoped<IBarcodeTemplateRepository, BarcodeTemplateRepository>();
        services.AddScoped<IBarcodeTemplateSearchReadStore, BarcodeTemplateSearchReadStore>();

        services.AddScoped<IBarcodeDefinitionRepository, BarcodeDefinitionRepository>();
        services.AddScoped<IBarcodeDefinitionSearchReadStore, BarcodeDefinitionSearchReadStore>();

        return services;
    }
}
