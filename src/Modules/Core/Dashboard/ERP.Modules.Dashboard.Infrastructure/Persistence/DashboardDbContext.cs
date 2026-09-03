using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Dashboard.Infrastructure.Persistence;

public sealed class DashboardDbContext(DbContextOptions<DashboardDbContext> options) : DbContext(options)
{
    public DbSet<DashboardDefinition> DashboardDefinitions => Set<DashboardDefinition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dashboard");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DashboardDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
