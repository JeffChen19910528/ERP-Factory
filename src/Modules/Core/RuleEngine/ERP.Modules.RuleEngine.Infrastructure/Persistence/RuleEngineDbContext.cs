using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence;

public sealed class RuleEngineDbContext(DbContextOptions<RuleEngineDbContext> options) : DbContext(options)
{
    public DbSet<RuleDefinition> RuleDefinitions => Set<RuleDefinition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ruleengine");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RuleEngineDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
