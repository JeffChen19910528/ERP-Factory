namespace ERP.Modules.Finance.Domain.LedgerBalances;

public interface ILedgerBalanceRepository
{
    Task<LedgerBalance?> GetByAccountAndPeriodAsync(
        Guid companyId, Guid accountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Backs OpeningBalance carry-forward (Business Rule 7) - the first existing LedgerBalance row
    /// for this Account among <paramref name="fiscalPeriodIdsOrderedByRecency"/> (most recent Fiscal Period
    /// first - the caller, which already holds every FiscalYear's own Periods, computes this ordering). Null
    /// means this is the Account's first-ever period (OpeningBalance = 0).</summary>
    Task<LedgerBalance?> GetLatestExistingAsync(
        Guid companyId, Guid accountId, IReadOnlyList<Guid> fiscalPeriodIdsOrderedByRecency, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerBalance>> GetByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, Guid? accountId, CancellationToken cancellationToken = default);

    void Add(LedgerBalance ledgerBalance);

    void Update(LedgerBalance ledgerBalance);
}
