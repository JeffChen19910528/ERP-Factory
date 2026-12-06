using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using CurrencyEntity = global::ERP.Modules.Currency.Domain.Currencies.Currency;

namespace ERP.Modules.Currency.Infrastructure.Persistence;

public sealed class CurrencyDbContext(DbContextOptions<CurrencyDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<CurrencyEntity> Currencies => Set<CurrencyEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("master");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CurrencyDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
