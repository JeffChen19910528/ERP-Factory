using ERP.Modules.Tax.Domain.TaxProfiles;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public sealed class TaxDbContext(DbContextOptions<TaxDbContext> options) : DbContext(options)
{
    public DbSet<TaxProfile> TaxProfiles => Set<TaxProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
