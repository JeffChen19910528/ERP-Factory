using Microsoft.EntityFrameworkCore;
using SupplierEntity = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.Infrastructure.Persistence;

public sealed class SupplierDbContext(DbContextOptions<SupplierDbContext> options) : DbContext(options)
{
    public DbSet<SupplierEntity> Suppliers => Set<SupplierEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupplierDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
