using ERP.SharedKernel.Exceptions;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.JournalEntries.Services;

/// <summary>Shared by CreateJournalEntryCommandHandler (Create-time check) and
/// PostJournalEntryCommandHandler (re-checked at Post time, in case the period closed in between - Business
/// Rule 6, docs/specifications/usecases/finance/GeneralLedger.md).</summary>
public static class FiscalPeriodResolution
{
    public static async Task RequireOpenAsync(
        IFiscalYearRepository fiscalYearRepository, Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, fiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

        var period = fiscalYear.Periods.FirstOrDefault(p => p.Id == fiscalPeriodId)
            ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

        if (period.Status != FiscalPeriodStatus.Open)
        {
            throw new BusinessRuleViolationException("FISCAL_PERIOD_NOT_OPEN", "A Journal Entry may post only into a Fiscal Period whose own Status is Open.");
        }
    }
}
