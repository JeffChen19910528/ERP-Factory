using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Mapping;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Closing.Queries.RunClosingReadinessQuery;

/// <summary>A read-only preview - calls ClosingReadinessService WITHOUT persisting anything, for the
/// frontend's own Readiness screen before a Closing Officer decides to Create a Draft PeriodClosing
/// (docs/specifications/usecases/finance/FinancialClosing.md, Lifecycle - Draft).</summary>
public sealed record RunClosingReadinessQuery(Guid FiscalPeriodId) : IQuery<ClosingReadinessDto>;

public sealed class RunClosingReadinessQueryHandler(
    IFiscalYearRepository fiscalYearRepository, ClosingReadinessService readinessService, ICurrentUserContext currentUser)
    : IRequestHandler<RunClosingReadinessQuery, ClosingReadinessDto>
{
    public async Task<ClosingReadinessDto> Handle(RunClosingReadinessQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);

        var period = fiscalYear.Periods.First(p => p.Id == request.FiscalPeriodId);

        var items = await readinessService.RunPeriodChecklistAsync(companyId, request.FiscalPeriodId, period.EndDate, cancellationToken);

        return items.ToReadinessDto(request.FiscalPeriodId);
    }
}
