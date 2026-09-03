using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Currency.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class CurrencyDbContextFactory : IDesignTimeDbContextFactory<CurrencyDbContext>
{
    public CurrencyDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CurrencyDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_MasterData_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "master"));

        return new CurrencyDbContext(optionsBuilder.Options);
    }
}
