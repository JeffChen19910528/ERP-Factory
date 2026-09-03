using Microsoft.EntityFrameworkCore;
using PriceListEntity = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;

namespace ERP.Modules.PriceList.Infrastructure.Persistence;

public sealed class PriceListDbContext(DbContextOptions<PriceListDbContext> options) : DbContext(options)
{
    public DbSet<PriceListEntity> PriceLists => Set<PriceListEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PriceListDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
