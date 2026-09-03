using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence.Repositories;

public sealed class RuleDefinitionRepository(RuleEngineDbContext dbContext) : EfRepository<RuleDefinition, Guid>(dbContext), IRuleDefinitionRepository
{
    public Task<bool> CodeExistsAsync(Guid tenantId, string code, int version, CancellationToken cancellationToken = default) =>
        dbContext.RuleDefinitions.AnyAsync(r => r.TenantId == tenantId && r.Code == code && r.Version == version, cancellationToken);

    public Task<RuleDefinition?> GetActiveByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.RuleDefinitions.FirstOrDefaultAsync(
            r => r.TenantId == tenantId && r.Code == code && r.Status == RuleDefinitionStatus.Active, cancellationToken);

    public async Task<IReadOnlyCollection<RuleDefinition>> GetActiveByCategoryAsync(Guid tenantId, string category, CancellationToken cancellationToken = default) =>
        await dbContext.RuleDefinitions
            .Where(r => r.TenantId == tenantId && r.Category == category && r.Status == RuleDefinitionStatus.Active)
            .OrderBy(r => r.Priority)
            .ToListAsync(cancellationToken);

}
