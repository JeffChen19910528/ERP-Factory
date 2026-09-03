namespace ERP.Modules.Finance.Domain.Accounts;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeAccountId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs GetAccountTreeQuery's own in-memory tree assembly (Business Rule 11) - a flat,
    /// Company-scoped load, never a stored/materialized tree.</summary>
    Task<IReadOnlyList<Account>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    void Add(Account account);

    void Update(Account account);
}
