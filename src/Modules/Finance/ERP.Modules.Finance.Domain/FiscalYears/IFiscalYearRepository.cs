namespace ERP.Modules.Finance.Domain.FiscalYears;

public interface IFiscalYearRepository
{
    Task<FiscalYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Backs Open's own overlap guard (Business Rule 2) - every Fiscal Year for the Company, loaded
    /// flat so the Application layer can check date-range overlap itself.</summary>
    Task<IReadOnlyList<FiscalYear>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Resolves the Fiscal Period whose own StartDate..EndDate contains <paramref name="onDate"/>
    /// for the given Company - used both by manual Journal Entry Create/Post and by the automatic Inventory
    /// event handlers (General Ledger's own Edge Cases: "no Fiscal Year opened yet" resolves to null, never
    /// auto-created).</summary>
    Task<FiscalYear?> GetByPeriodDateAsync(Guid companyId, DateOnly onDate, CancellationToken cancellationToken = default);

    /// <summary>Resolves the owning FiscalYear (so its own FiscalPeriod.Status can be re-checked) for a
    /// known FiscalPeriodId - used by CreateJournalEntryCommandHandler/PostJournalEntryCommandHandler
    /// (Business Rule 3/6).</summary>
    Task<FiscalYear?> GetByFiscalPeriodIdAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(FiscalYear fiscalYear);

    void Update(FiscalYear fiscalYear);
}
