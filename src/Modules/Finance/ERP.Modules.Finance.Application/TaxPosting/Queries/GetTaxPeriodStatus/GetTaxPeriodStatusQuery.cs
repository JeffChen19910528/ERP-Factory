using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxPeriodStatus;

/// <summary>
/// "Tax Period Status" is not a new concept: every Tax Posting Fiscal Period IS the existing Financial
/// Closing FiscalPeriod - this query is a thin read over that same aggregate, never a duplicate period-control
/// system (docs/specifications/usecases/finance/TaxPosting.md).
/// </summary>
public sealed record GetTaxPeriodStatusQuery(Guid FiscalPeriodId) : IQuery<TaxPeriodStatusDto>;

public sealed class GetTaxPeriodStatusQueryHandler(IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxPeriodStatusQuery, TaxPeriodStatusDto>
{
    public async Task<TaxPeriodStatusDto> Handle(GetTaxPeriodStatusQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to view a Tax Period Status.");

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);

        var period = fiscalYear.Periods.FirstOrDefault(p => p.Id == request.FiscalPeriodId)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);

        return new TaxPeriodStatusDto(period.Id, period.Status.ToString(), period.Status == FiscalPeriodStatus.Open);
    }
}
