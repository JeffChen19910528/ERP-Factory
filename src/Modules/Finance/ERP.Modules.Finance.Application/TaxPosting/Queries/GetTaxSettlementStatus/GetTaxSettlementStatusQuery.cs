using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementStatus;

public sealed record GetTaxSettlementStatusQuery(Guid FiscalPeriodId, Guid TaxProfileId) : IQuery<TaxSettlementStatusDto>;

public sealed class GetTaxSettlementStatusQueryHandler(ITaxSettlementRepository settlementRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxSettlementStatusQuery, TaxSettlementStatusDto>
{
    public async Task<TaxSettlementStatusDto> Handle(GetTaxSettlementStatusQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to view a Tax Settlement Status.");

        var settlement = await settlementRepository.GetLatestByPeriodAndProfileAsync(
            companyId, request.FiscalPeriodId, request.TaxProfileId, cancellationToken);

        return settlement is null
            ? new TaxSettlementStatusDto(false, null, null, null, null, null)
            : new TaxSettlementStatusDto(
                true, settlement.Id, settlement.Status.ToString(), settlement.TotalInputTax, settlement.TotalOutputTax, settlement.NetAmount);
    }
}
