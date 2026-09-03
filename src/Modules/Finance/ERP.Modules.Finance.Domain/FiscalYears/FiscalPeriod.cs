using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.FiscalYears;

/// <summary>
/// Owned child entity of FiscalYear - one per evenly-spaced slice of the Year's own StartDate..EndDate range
/// (Business Rule 2/3, docs/specifications/usecases/finance/GeneralLedger.md). Auto-generated only at
/// FiscalYear.Open time - no manual Period Create/Delete command exists (Constraints). Status is a
/// three-value lifecycle: Open<->Locked->Closed, with Reopen available from Locked or Closed back to Open, a
/// deliberately separate, more sensitive permission than the routine Close/Lock.
/// </summary>
public sealed class FiscalPeriod : Entity<Guid>
{
    public Guid FiscalYearId { get; private set; }

    public int PeriodNumber { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public FiscalPeriodStatus Status { get; private set; }

    private FiscalPeriod()
    {
    }

    internal FiscalPeriod(Guid fiscalYearId, int periodNumber, DateOnly startDate, DateOnly endDate)
        : base(Guid.NewGuid())
    {
        FiscalYearId = fiscalYearId;
        PeriodNumber = periodNumber;
        StartDate = startDate;
        EndDate = endDate;
        Status = FiscalPeriodStatus.Open;
    }

    internal void Close()
    {
        if (Status == FiscalPeriodStatus.Closed)
        {
            throw new BusinessRuleViolationException("FISCAL_PERIOD_INVALID_TRANSITION", "This Fiscal Period is already Closed.");
        }

        Status = FiscalPeriodStatus.Closed;
    }

    internal void Lock()
    {
        if (Status != FiscalPeriodStatus.Open)
        {
            throw new BusinessRuleViolationException("FISCAL_PERIOD_INVALID_TRANSITION", "Only an Open Fiscal Period can be Locked.");
        }

        Status = FiscalPeriodStatus.Locked;
    }

    internal void Reopen()
    {
        if (Status == FiscalPeriodStatus.Open)
        {
            throw new BusinessRuleViolationException("FISCAL_PERIOD_INVALID_TRANSITION", "This Fiscal Period is already Open.");
        }

        Status = FiscalPeriodStatus.Open;
    }
}
