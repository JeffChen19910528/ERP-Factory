namespace ERP.Modules.Finance.Domain.PostingRules;

public interface IPostingRuleRepository
{
    Task<PostingRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Backs Create's own one-Active-rule-per-(EventType,Direction) uniqueness guard (Business Rule
    /// 4, POSTING_RULE_ALREADY_ACTIVE_FOR_EVENT) and the automatic Inventory event handlers' own rule
    /// resolution.</summary>
    Task<PostingRule?> GetActiveByEventAsync(
        Guid companyId, string eventType, string? direction, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PostingRule>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    void Add(PostingRule postingRule);

    void Update(PostingRule postingRule);
}
