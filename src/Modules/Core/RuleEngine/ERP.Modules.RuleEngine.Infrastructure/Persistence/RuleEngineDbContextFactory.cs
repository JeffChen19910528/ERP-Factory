using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class RuleEngineDbContextFactory : IDesignTimeDbContextFactory<RuleEngineDbContext>
{
    public RuleEngineDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<RuleEngineDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_RuleEngine_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "ruleengine"));

        return new RuleEngineDbContext(optionsBuilder.Options);
    }
}
