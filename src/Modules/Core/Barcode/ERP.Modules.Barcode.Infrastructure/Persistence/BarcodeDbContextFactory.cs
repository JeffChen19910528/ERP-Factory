using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Barcode.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class BarcodeDbContextFactory : IDesignTimeDbContextFactory<BarcodeDbContext>
{
    public BarcodeDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BarcodeDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_Barcode_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "barcode"));

        return new BarcodeDbContext(optionsBuilder.Options);
    }
}
