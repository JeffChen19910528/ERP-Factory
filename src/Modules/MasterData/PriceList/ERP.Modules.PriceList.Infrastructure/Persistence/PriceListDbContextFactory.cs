using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.PriceList.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class PriceListDbContextFactory : IDesignTimeDbContextFactory<PriceListDbContext>
{
    public PriceListDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PriceListDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_MasterData_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master"));

        return new PriceListDbContext(optionsBuilder.Options);
    }
}
