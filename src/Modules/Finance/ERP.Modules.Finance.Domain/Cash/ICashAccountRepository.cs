namespace ERP.Modules.Finance.Domain.Cash;

public interface ICashAccountRepository
{
    Task<CashAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeCashAccountId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService CashPeriodClosingComplete check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - every Active
    /// CashAccount in the Company.</summary>
    Task<IReadOnlyList<CashAccount>> GetAllActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    void Add(CashAccount cashAccount);

    void Update(CashAccount cashAccount);
}
