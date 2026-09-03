using ERP.Modules.ImportExport.Application.ExportBatches.Jobs;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.ImportExport.Infrastructure.Jobs;
using ERP.Modules.ImportExport.Infrastructure.Parsing;
using ERP.Modules.ImportExport.Infrastructure.Persistence;
using ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;
using ERP.Modules.ImportExport.Infrastructure.Security;
using ERP.Modules.ImportExport.Infrastructure.Storage;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.ImportExport.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddImportExportInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ImportExportDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("ImportExport") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "importexport")));

        services.AddScoped<IUnitOfWork, ImportExportUnitOfWork>();
        services.AddScoped<IImportBatchRepository, ImportBatchRepository>();
        services.AddScoped<IExportBatchRepository, ExportBatchRepository>();

        services.Configure<ImportExportStorageOptions>(configuration.GetSection(ImportExportStorageOptions.SectionName));
        services.AddScoped<IImportExportFileStorage, LocalImportExportFileStorage>();
        services.AddScoped<IFileVirusScanner, NoOpFileVirusScanner>();

        services.AddScoped<IFileParser, CsvFileParser>();
        services.AddScoped<IFileParser, ExcelFileParser>();

        services.AddScoped<IExportBatchJob, ExportBatchJob>();

        return services;
    }
}
