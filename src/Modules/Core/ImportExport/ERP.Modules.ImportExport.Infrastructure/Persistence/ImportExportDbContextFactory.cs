using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class ImportExportDbContextFactory : IDesignTimeDbContextFactory<ImportExportDbContext>
{
    public ImportExportDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ImportExportDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_ImportExport_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "importexport"));

        return new ImportExportDbContext(optionsBuilder.Options);
    }
}
