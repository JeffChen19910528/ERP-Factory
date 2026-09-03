using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class RfDeviceDbContextFactory : IDesignTimeDbContextFactory<RfDeviceDbContext>
{
    public RfDeviceDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<RfDeviceDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_RfDevice_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "rf_device"));

        return new RfDeviceDbContext(optionsBuilder.Options);
    }
}
