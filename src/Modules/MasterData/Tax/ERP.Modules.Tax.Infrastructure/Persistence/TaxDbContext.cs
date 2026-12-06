using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public sealed class TaxDbContext(DbContextOptions<TaxDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<TaxProfile> TaxProfiles => Set<TaxProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
