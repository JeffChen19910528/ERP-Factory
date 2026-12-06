using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using PriceListEntity = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;

namespace ERP.Modules.PriceList.Infrastructure.Persistence;

public sealed class PriceListDbContext(DbContextOptions<PriceListDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<PriceListEntity> PriceLists => Set<PriceListEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PriceListDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
