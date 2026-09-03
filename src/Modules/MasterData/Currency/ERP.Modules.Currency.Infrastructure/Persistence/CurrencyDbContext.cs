using Microsoft.EntityFrameworkCore;
using CurrencyEntity = global::ERP.Modules.Currency.Domain.Currencies.Currency;

namespace ERP.Modules.Currency.Infrastructure.Persistence;

public sealed class CurrencyDbContext(DbContextOptions<CurrencyDbContext> options) : DbContext(options)
{
    public DbSet<CurrencyEntity> Currencies => Set<CurrencyEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CurrencyDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
