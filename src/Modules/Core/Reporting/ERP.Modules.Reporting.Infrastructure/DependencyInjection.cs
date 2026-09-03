using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.ReportDefinitions.Queries.SearchReportDefinitions;
using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.SearchExecutionHistory;
using ERP.Modules.Reporting.Application.ReportSchedules.Queries.SearchReportSchedules;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.Modules.Reporting.Infrastructure.Export;
using ERP.Modules.Reporting.Infrastructure.Jobs;
using ERP.Modules.Reporting.Infrastructure.Persistence;
using ERP.Modules.Reporting.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;
using ERP.Modules.Reporting.Infrastructure.Storage;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Reporting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddReportingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ReportingDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Reporting") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "reporting")));

        services.AddScoped<IUnitOfWork, ReportingUnitOfWork>();
        services.AddScoped<IReportDefinitionRepository, ReportDefinitionRepository>();
        services.AddScoped<IReportExecutionRepository, ReportExecutionRepository>();
        services.AddScoped<IReportScheduleRepository, ReportScheduleRepository>();
        services.AddScoped<IReportDefinitionSearchReadStore, ReportDefinitionSearchReadStore>();
        services.AddScoped<IReportExecutionSearchReadStore, ReportExecutionSearchReadStore>();
        services.AddScoped<IReportScheduleSearchReadStore, ReportScheduleSearchReadStore>();

        services.Configure<ReportingStorageOptions>(configuration.GetSection(ReportingStorageOptions.SectionName));
        services.AddScoped<IReportResultStorage, FileSystemReportResultStorage>();

        services.AddScoped<IReportExporter, CsvReportExporter>();
        services.AddScoped<IReportExporter, ExcelReportExporter>();
        services.AddScoped<IReportExporter, PdfReportExporter>();

        services.AddScoped<IReportExecutionJob, ReportExecutionJob>();

        return services;
    }
}
