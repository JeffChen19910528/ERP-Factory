using ERP.Modules.Identity.Domain.Tenants;
using ERP.Modules.Identity.Domain.Users;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Identity.Infrastructure.Persistence;

/// <summary>Owns the "identity" schema exclusively (database-standard.md / module-boundary-standard.md).</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
