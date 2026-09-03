using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.ImportExport.Application.ExportBatches.Services;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Application.RolePermissionAssignmentProvider;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.ImportExport.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddImportExportApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddSingleton<IImportableEntityProviderRegistry, ImportableEntityProviderRegistry>();
        services.AddSingleton<IFileParserRegistry, FileParserRegistry>();

        // The Import pipeline's one demonstration provider - a Core/platform concept (bulk Role-to-
        // Permission assignment), not a business module. Any other module registers its own
        // IImportableEntityProvider from its own AddXModule extension the same way - ImportExport never
        // references that module. Export reuses Reporting Engine's own IReportDataProviderRegistry
        // directly (see ExportBatchRunner's doc comment) rather than a second provider abstraction, so no
        // equivalent "one demonstration IExportableEntityProvider" is registered here - Core.AuditLog
        // (already registered by Reporting Engine) is exported for free.
        services.AddScoped<IImportableEntityProvider, RolePermissionAssignmentImportProvider>();

        services.AddScoped<IExportBatchRunner, ExportBatchRunner>();

        return services;
    }
}
