namespace ERP.Modules.Finance.Domain.JournalEntries;

public interface IJournalEntryRepository
{
    Task<JournalEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JournalEntry>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Backs GetGeneralLedgerDetailQuery (Financial Reports) - every Journal Entry referencing the
    /// given Fiscal Period, DB-filtered rather than loaded whole-Company, mirroring
    /// ILedgerBalanceRepository.GetByFiscalPeriodAsync's own Period-scoped shape.</summary>
    Task<IReadOnlyList<JournalEntry>> GetByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Backs PrepareFiscalYearClosingCommand's own FISCAL_YEAR_HAS_DRAFT_ENTRIES check (Business
    /// Rule 9) - true when any Draft Journal Entry references any of the supplied Fiscal Period ids.</summary>
    Task<bool> HasDraftEntryForPeriodsAsync(
        Guid companyId, IReadOnlyCollection<Guid> fiscalPeriodIds, CancellationToken cancellationToken = default);

    void Add(JournalEntry journalEntry);

    void Update(JournalEntry journalEntry);
}
