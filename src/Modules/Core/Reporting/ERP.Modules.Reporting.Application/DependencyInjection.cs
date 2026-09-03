using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Reporting.Application.AuditLogProvider;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Application.ReportExecutions.Services;
using ERP.Modules.Reporting.Application.ReportSchedules.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Reporting.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddReportingApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddSingleton<IReportDataProviderRegistry, ReportDataProviderRegistry>();
        services.AddSingleton<IReportExporterRegistry, ReportExporterRegistry>();

        // The Reporting Engine's one demonstration provider - a Core/platform data source, not a business
        // module. Any other module registers its own IReportDataProvider from its own AddXModule
        // extension the same way - Reporting never references that module.
        services.AddScoped<IReportDataProvider, AuditLogReportDataProvider>();

        services.AddScoped<IReportExecutionRunner, ReportExecutionRunner>();
        services.AddScoped<IReportScheduleRunner, ReportScheduleRunner>();

        return services;
    }
}
