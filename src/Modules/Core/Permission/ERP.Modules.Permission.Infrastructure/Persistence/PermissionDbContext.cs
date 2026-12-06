using ERP.Modules.Permission.Domain.Catalog;
using ERP.Modules.Permission.Domain.Roles;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Permission.Infrastructure.Persistence;

public sealed class PermissionDbContext(DbContextOptions<PermissionDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<Role> Roles => Set<Role>();

    public DbSet<PermissionDefinition> PermissionDefinitions => Set<PermissionDefinition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("permission");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PermissionDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
