using ERP.SharedKernel.Exceptions;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Services;

/// <summary>Shared "as of a Fiscal Period" resolution for Financial Reports' Balance Sheet and Cash Flow
/// Statement (docs/specifications/usecases/finance/FinancialReports.md) - both need every Fiscal Period at or
/// before a target Period, ordered by recency, to pass to ILedgerBalanceRepository.GetLatestExistingAsync
/// (the same lookup LedgerBalancePostingService's own GetPriorFiscalPeriodIdsOrderedByRecencyAsync already
/// established for OpeningBalance carry-forward). A plain static helper, not a DI service, since it holds no
/// state of its own beyond the supplied repository - avoids duplicating this resolution twice.</summary>
internal static class FiscalPeriodAsOfResolver
{
    public static async Task<FiscalPeriodAsOfContext> ResolveAsync(
        IFiscalYearRepository fiscalYearRepository, Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var fiscalYears = await fiscalYearRepository.GetAllByCompanyAsync(companyId, cancellationToken);
        var allPeriods = fiscalYears.SelectMany(y => y.Periods).ToList();

        var target = allPeriods.FirstOrDefault(p => p.Id == fiscalPeriodId)
            ?? throw new EntityNotFoundException("FiscalPeriod", fiscalPeriodId);

        var atOrBefore = allPeriods
            .Where(p => p.StartDate <= target.StartDate)
            .OrderByDescending(p => p.StartDate)
            .ThenByDescending(p => p.PeriodNumber)
            .Select(p => p.Id)
            .ToList();

        var strictlyBefore = allPeriods
            .Where(p => p.Id != fiscalPeriodId && p.StartDate <= target.StartDate)
            .OrderByDescending(p => p.StartDate)
            .ThenByDescending(p => p.PeriodNumber)
            .Select(p => p.Id)
            .ToList();

        return new FiscalPeriodAsOfContext(atOrBefore, strictlyBefore);
    }
}

/// <summary>AtOrBeforeOrderedDesc always has the target Period itself first (Periods never share a
/// StartDate) - pass directly to GetLatestExistingAsync for an "as of this Period" ClosingBalance.
/// StrictlyBeforeOrderedDesc excludes the target Period - pass for "as of the immediately preceding
/// Period".</summary>
internal sealed record FiscalPeriodAsOfContext(IReadOnlyList<Guid> AtOrBeforeOrderedDesc, IReadOnlyList<Guid> StrictlyBeforeOrderedDesc);
