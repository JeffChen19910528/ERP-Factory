using ERP.SharedKernel.Exceptions;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using FiscalYearStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYearStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Budget.Services;

/// <summary>
/// Budget's own Fiscal Year guard, deliberately separate from JournalEntries' FiscalPeriodResolution because
/// the two ask different questions: Journal asks whether a single Fiscal Period is Open enough to post into,
/// Budget asks whether a whole Fiscal Year is Open enough to plan against and whether a Fiscal Period belongs
/// to that same Fiscal Year (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 5 and
/// Business Rule 3). Budget never posts, so it never re-checks FiscalPeriod.Status.
/// </summary>
public static class BudgetFiscalYearResolution
{
    public static async Task<FiscalYearAggregate> RequireOpenInCompanyAsync(
        IFiscalYearRepository fiscalYearRepository, Guid companyId, Guid fiscalYearId, CancellationToken cancellationToken)
    {
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", fiscalYearId);

        if (fiscalYear.CompanyId != companyId)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_NOT_IN_COMPANY", "The referenced Fiscal Year does not belong to the caller's own Company.");
        }

        if (fiscalYear.Status != FiscalYearStatus.Open)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_NOT_OPEN", "A Budget Definition may only be created against an Open Fiscal Year.");
        }

        return fiscalYear;
    }

    /// <summary>Loads the Definition's own Fiscal Year purely so Budget Line's Fiscal Period membership can be
    /// checked against it - no Open guard here, because Lines may still be revised on a Fiscal Year that has
    /// already moved to PendingClose.</summary>
    public static async Task<FiscalYearAggregate> RequireInCompanyAsync(
        IFiscalYearRepository fiscalYearRepository, Guid companyId, Guid fiscalYearId, CancellationToken cancellationToken)
    {
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", fiscalYearId);

        if (fiscalYear.CompanyId != companyId)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_NOT_IN_COMPANY", "The referenced Fiscal Year does not belong to the caller's own Company.");
        }

        return fiscalYear;
    }
}
