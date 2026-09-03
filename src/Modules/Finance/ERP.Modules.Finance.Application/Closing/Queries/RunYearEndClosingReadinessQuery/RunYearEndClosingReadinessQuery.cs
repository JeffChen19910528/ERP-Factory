using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.Queries.RunYearEndClosingReadinessQuery;

/// <summary>Year-End Closing's own single derived check - every FiscalPeriod in the Year must have an Executed
/// PeriodClose PeriodClosing row (docs/specifications/usecases/finance/FinancialClosing.md, "Closing Checklist
/// - Year-End Closing's own checklist"). A read-only preview, never persisted.</summary>
public sealed record RunYearEndClosingReadinessQuery(Guid FiscalYearId) : IQuery<YearEndClosingReadinessDto>;

public sealed record YearEndClosingReadinessDto(Guid FiscalYearId, bool EveryPeriodClosed, bool EveryPeriodHasExecutedPeriodClose, bool IsReady);

public sealed class RunYearEndClosingReadinessQueryHandler(
    IFiscalYearRepository fiscalYearRepository, IPeriodClosingRepository periodClosingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<RunYearEndClosingReadinessQuery, YearEndClosingReadinessDto>
{
    public async Task<YearEndClosingReadinessDto> Handle(RunYearEndClosingReadinessQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);

        var periodIds = fiscalYear.Periods.Select(p => p.Id).ToList();
        var everyPeriodClosed = fiscalYear.Periods.All(p => p.Status == FiscalPeriodStatus.Closed);
        var everyPeriodExecuted = await periodClosingRepository.HasExecutedPeriodCloseForEveryPeriodAsync(companyId, periodIds, cancellationToken);

        return new YearEndClosingReadinessDto(request.FiscalYearId, everyPeriodClosed, everyPeriodExecuted, everyPeriodClosed && everyPeriodExecuted);
    }
}
