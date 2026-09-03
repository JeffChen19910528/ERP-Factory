using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Identity.Infrastructure.Persistence;

/// <summary>
/// Design-time only factory so `dotnet ef migrations add` works without spinning up the full Host.
/// The connection string here is never used at runtime - ERP.WebHost supplies the real one from
/// configuration/secret manager (security-standard.md: never hardcode connection strings).
/// </summary>
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_Identity_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "identity"));

        return new IdentityDbContext(optionsBuilder.Options);
    }
}
