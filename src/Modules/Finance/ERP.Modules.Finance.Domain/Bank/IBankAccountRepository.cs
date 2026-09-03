namespace ERP.Modules.Finance.Domain.Bank;

public interface IBankAccountRepository
{
    Task<BankAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeBankAccountId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService BankPeriodClosingComplete check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - every Active
    /// BankAccount in the Company.</summary>
    Task<IReadOnlyList<BankAccount>> GetAllActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    void Add(BankAccount bankAccount);

    void Update(BankAccount bankAccount);
}
