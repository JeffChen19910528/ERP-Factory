using ERP.Modules.Identity.Domain.Tenants;
using ERP.Modules.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Identity.Infrastructure.Persistence;

/// <summary>Owns the "identity" schema exclusively (database-standard.md / module-boundary-standard.md).</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
