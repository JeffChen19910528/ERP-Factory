using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetForeignCurrencyBalances;

/// <summary>Wraps RevaluationPreviewService.GetForeignCurrencyBalancesAsync - the "Foreign Currency Balance /
/// Currency Exposure" read model (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md,
/// Reporting Requirements #2).</summary>
public sealed record GetForeignCurrencyBalancesQuery(Guid FiscalPeriodId, DateOnly AsOfDate, Guid? CurrencyId)
    : IQuery<ForeignCurrencyBalanceReportDto>;

public sealed class GetForeignCurrencyBalancesQueryHandler(RevaluationPreviewService previewService, ICurrentUserContext currentUser)
    : IRequestHandler<GetForeignCurrencyBalancesQuery, ForeignCurrencyBalanceReportDto>
{
    public async Task<ForeignCurrencyBalanceReportDto> Handle(GetForeignCurrencyBalancesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        return await previewService.GetForeignCurrencyBalancesAsync(
            companyId, request.FiscalPeriodId, request.AsOfDate, request.CurrencyId, cancellationToken);
    }
}
