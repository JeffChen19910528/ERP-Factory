using ERP.Modules.Finance.Domain.FiscalYears.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.FiscalYears;

/// <summary>
/// Aggregate Root. Company-owned, owns FiscalPeriod children - header/owned-lines, mirrors PickList's own
/// shape (docs/specifications/usecases/finance/GeneralLedger.md, "Aggregate shapes"). Code/StartDate/EndDate
/// are immutable after Create (Constraints); periods are auto-generated only, no manual Period Create/Delete
/// command exists. Status: Open -> PendingClose, terminal this sprint (Business Rule 9).
/// </summary>
public sealed class FiscalYear : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<FiscalPeriod> _periods = [];

    public string Code { get; private set; } = null!;

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public FiscalYearStatus Status { get; private set; }

    public IReadOnlyCollection<FiscalPeriod> Periods => _periods.AsReadOnly();

    private FiscalYear()
    {
    }

    private FiscalYear(Guid id, Guid tenantId, Guid companyId, string code, DateOnly startDate, DateOnly endDate, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        StartDate = startDate;
        EndDate = endDate;
        Status = FiscalYearStatus.Open;
        MarkCreated(createdBy);
    }

    /// <summary>Generates <paramref name="periodCount"/> evenly-spaced FiscalPeriod children spanning
    /// StartDate..EndDate, each Status = Open (Business Rule 2). Overlap-against-another-Fiscal-Year-in-the-
    /// same-Company checking is the Application layer's own responsibility (it alone can query
    /// IFiscalYearRepository) - this aggregate only validates its own internal date consistency.</summary>
    public static FiscalYear Open(
        Guid tenantId, Guid companyId, string code, DateOnly startDate, DateOnly endDate, int periodCount, Guid createdBy)
    {
        RequireField(code, "FISCAL_YEAR_CODE_REQUIRED", "Fiscal Year Code is required.");

        if (endDate <= startDate)
        {
            throw new DomainException("FISCAL_YEAR_DATE_RANGE_INVALID", "End Date must be after Start Date.");
        }

        if (periodCount < 1)
        {
            throw new DomainException("FISCAL_YEAR_PERIOD_COUNT_INVALID", "Period Count must be at least 1.");
        }

        var fiscalYear = new FiscalYear(Guid.NewGuid(), tenantId, companyId, code.Trim(), startDate, endDate, createdBy);

        var totalDays = endDate.DayNumber - startDate.DayNumber;
        var daysPerPeriod = totalDays / periodCount;
        var cursor = startDate;

        for (var i = 1; i <= periodCount; i++)
        {
            var periodEnd = i == periodCount ? endDate : cursor.AddDays(daysPerPeriod);
            fiscalYear._periods.Add(new FiscalPeriod(fiscalYear.Id, i, cursor, periodEnd));
            cursor = periodEnd;
        }

        fiscalYear.RaiseDomainEvent(new FiscalYearOpened(fiscalYear.Id, tenantId, companyId, fiscalYear.Code, periodCount));

        return fiscalYear;
    }

    public void CloseFiscalPeriod(Guid fiscalPeriodId, Guid actorId)
    {
        GetPeriodOrThrow(fiscalPeriodId).Close();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalPeriodClosed(Id, fiscalPeriodId));
    }

    public void LockFiscalPeriod(Guid fiscalPeriodId, Guid actorId)
    {
        GetPeriodOrThrow(fiscalPeriodId).Lock();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalPeriodLocked(Id, fiscalPeriodId));
    }

    public void ReopenFiscalPeriod(Guid fiscalPeriodId, Guid actorId)
    {
        GetPeriodOrThrow(fiscalPeriodId).Reopen();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalPeriodReopened(Id, fiscalPeriodId));
    }

    /// <summary>Readiness gate only (Business Rule 9) - requires every Period Closed
    /// (FISCAL_YEAR_HAS_OPEN_PERIODS). The "no Draft entries referencing any of these Periods" half of the
    /// check is the Application layer's own responsibility (it alone can query IJournalEntryRepository) -
    /// <paramref name="hasDraftEntries"/> is the caller-supplied outcome of that check.</summary>
    public void PrepareClosing(bool hasDraftEntries, Guid actorId)
    {
        if (_periods.Any(p => p.Status != FiscalPeriodStatus.Closed))
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_HAS_OPEN_PERIODS", "Every Fiscal Period must be Closed before Year Closing Preparation can proceed.");
        }

        if (hasDraftEntries)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_HAS_DRAFT_ENTRIES", "No Journal Entry referencing this Fiscal Year's own Periods may still be Draft.");
        }

        Status = FiscalYearStatus.PendingClose;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalYearClosingPrepared(Id));
    }

    /// <summary>Financial Closing's own YearEndClosing Execute step, second half (after PrepareClosing has
    /// already moved Status to PendingClose) - PendingClose -> Closed, the terminal value General Ledger's own
    /// sprint explicitly deferred (docs/specifications/usecases/finance/FinancialClosing.md, Lifecycle -
    /// YearClose).</summary>
    public void CompleteYearEndClosing(Guid actorId)
    {
        if (Status != FiscalYearStatus.PendingClose)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_NOT_PENDING_CLOSE", "Only a Fiscal Year whose Status is PendingClose can complete Year-End Closing.");
        }

        Status = FiscalYearStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalYearClosed(Id));
    }

    /// <summary>Financial Closing's own YearEndClosing Execute step for YearReopen - only ever changes
    /// FiscalYearStatus back to Open; every FiscalPeriod's own Status is left completely untouched (Business
    /// Rule 7) - posting into any of them still requires its own, separate PeriodReopen attempt.</summary>
    public void ReopenYear(Guid actorId)
    {
        if (Status is not (FiscalYearStatus.PendingClose or FiscalYearStatus.Closed))
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_NOT_CLOSED_FOR_REOPENING", "Only a Fiscal Year whose Status is PendingClose or Closed can be Reopened.");
        }

        Status = FiscalYearStatus.Open;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FiscalYearReopened(Id));
    }

    private FiscalPeriod GetPeriodOrThrow(Guid fiscalPeriodId) =>
        _periods.FirstOrDefault(p => p.Id == fiscalPeriodId) ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
