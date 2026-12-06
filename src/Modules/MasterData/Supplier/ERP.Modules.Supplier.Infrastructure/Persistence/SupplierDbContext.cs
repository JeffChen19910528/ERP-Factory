using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using SupplierEntity = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.Infrastructure.Persistence;

public sealed class SupplierDbContext(DbContextOptions<SupplierDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<SupplierEntity> Suppliers => Set<SupplierEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupplierDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
