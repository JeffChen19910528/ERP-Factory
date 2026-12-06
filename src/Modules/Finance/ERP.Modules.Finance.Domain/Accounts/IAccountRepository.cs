namespace ERP.Modules.Finance.Domain.Accounts;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeAccountId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs GetAccountTreeQuery's own in-memory tree assembly (Business Rule 11) - a flat,
    /// Company-scoped load, never a stored/materialized tree.</summary>
    Task<IReadOnlyList<Account>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Batch lookup (single IN query, no change tracking) used by read-side queries that would
    /// otherwise call <see cref="GetByIdAsync"/> once per row (N+1).</summary>
    Task<IReadOnlyDictionary<Guid, Account>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    void Add(Account account);

    void Update(Account account);
}
