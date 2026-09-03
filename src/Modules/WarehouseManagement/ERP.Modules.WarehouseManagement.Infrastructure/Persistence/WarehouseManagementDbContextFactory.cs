using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class WarehouseManagementDbContextFactory : IDesignTimeDbContextFactory<WarehouseManagementDbContext>
{
    public WarehouseManagementDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<WarehouseManagementDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_WarehouseManagement_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "warehouse_management"));

        return new WarehouseManagementDbContext(optionsBuilder.Options);
    }
}
