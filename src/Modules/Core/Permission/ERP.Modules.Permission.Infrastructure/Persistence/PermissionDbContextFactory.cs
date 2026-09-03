using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Permission.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class PermissionDbContextFactory : IDesignTimeDbContextFactory<PermissionDbContext>
{
    public PermissionDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PermissionDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_Permission_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "permission"));

        return new PermissionDbContext(optionsBuilder.Options);
    }
}
