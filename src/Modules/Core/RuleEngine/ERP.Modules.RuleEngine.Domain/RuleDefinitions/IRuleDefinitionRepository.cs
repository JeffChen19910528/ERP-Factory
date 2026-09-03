using ERP.SharedKernel.Domain;

namespace ERP.Modules.RuleEngine.Domain.RuleDefinitions;

public interface IRuleDefinitionRepository : IRepository<RuleDefinition, Guid>
{
    Task<bool> CodeExistsAsync(Guid tenantId, string code, int version, CancellationToken cancellationToken = default);

    /// <summary>Used to enforce the "at most one Active version per Code" invariant at the Application layer.</summary>
    Task<RuleDefinition?> GetActiveByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    /// <summary>Ordered by Priority ascending (lower evaluates first) - the set an evaluation call for a Category needs.</summary>
    Task<IReadOnlyCollection<RuleDefinition>> GetActiveByCategoryAsync(Guid tenantId, string category, CancellationToken cancellationToken = default);
}
