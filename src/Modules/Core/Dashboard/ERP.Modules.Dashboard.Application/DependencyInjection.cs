using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Dashboard.Application.DashboardData.Services;
using ERP.Modules.Dashboard.Application.ReportExecutionHistoryProvider;
using ERP.Modules.Reporting.Application.Providers;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Dashboard.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddDashboardApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddSingleton<IDashboardEvaluationService, DashboardEvaluationService>();

        // Dashboard's own demonstration provider - registered into the SAME IReportDataProviderRegistry
        // Reporting Engine's own AddReportingApplication() already builds (that registry is a singleton
        // resolving IEnumerable<IReportDataProvider> lazily on first use, so registration order between
        // AddReportingApplication()/AddDashboardApplication() in Program.cs does not matter). Dashboard
        // deliberately does NOT register IReportDataProviderRegistry itself - doing so here would shadow
        // Reporting's own registration and silently lose every provider registered elsewhere.
        services.AddScoped<IReportDataProvider, ReportExecutionHistoryReportDataProvider>();

        return services;
    }
}
