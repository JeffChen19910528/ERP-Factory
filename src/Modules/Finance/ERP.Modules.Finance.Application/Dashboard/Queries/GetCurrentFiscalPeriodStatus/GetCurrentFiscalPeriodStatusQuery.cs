using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetCurrentFiscalPeriodStatus;

/// <summary>Financial Dashboard sprint - the Company's own currently Open Fiscal Period (the period a
/// Closing Officer is actively working in), resolved by scanning every Fiscal Year's own Periods for the
/// first Open one. Returns null when no Fiscal Period is Open (e.g. every Year is fully Closed or none has
/// been opened yet).
///
/// Deliberately does NOT call ClosingReadinessService.RunPeriodChecklistAsync (per the spec's own explicit
/// engineering-judgment carve-out): that service constructor-injects eleven repositories across Journal
/// Entry/Voucher/SupplierInvoice/CustomerInvoice/Cash/Bank/Depreciation/FixedAsset, all of which this thin
/// dashboard rollup would otherwise need to inject purely to satisfy DI, well beyond a "current period status"
/// widget's own scope, and RunClosingReadinessQuery already exposes an equivalent read-only checklist preview
/// for a caller that specifically wants it. This query returns period identity/dates/Status only.</summary>
public sealed record GetCurrentFiscalPeriodStatusQuery : IQuery<FiscalPeriodStatusDto?>;

public sealed class GetCurrentFiscalPeriodStatusQueryHandler(IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCurrentFiscalPeriodStatusQuery, FiscalPeriodStatusDto?>
{
    public async Task<FiscalPeriodStatusDto?> Handle(GetCurrentFiscalPeriodStatusQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYears = await fiscalYearRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        foreach (var fiscalYear in fiscalYears.OrderByDescending(y => y.StartDate))
        {
            var openPeriod = fiscalYear.Periods
                .Where(p => p.Status == FiscalPeriodStatus.Open)
                .OrderBy(p => p.PeriodNumber)
                .FirstOrDefault();

            if (openPeriod is not null)
            {
                return new FiscalPeriodStatusDto(
                    openPeriod.Id, fiscalYear.Id, openPeriod.PeriodNumber, openPeriod.StartDate, openPeriod.EndDate, openPeriod.Status.ToString());
            }
        }

        return null;
    }
}
