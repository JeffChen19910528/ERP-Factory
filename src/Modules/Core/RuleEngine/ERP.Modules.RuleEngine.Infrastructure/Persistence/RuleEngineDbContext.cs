using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence;

public sealed class RuleEngineDbContext(DbContextOptions<RuleEngineDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<RuleDefinition> RuleDefinitions => Set<RuleDefinition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ruleengine");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RuleEngineDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
