using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.PreviewTaxSettlement;

/// <summary>Read-only aggregation of the still-unsettled Posted Tax Postings for one Fiscal Period/Tax
/// Profile - no persistence, no Voucher.</summary>
public sealed record PreviewTaxSettlementQuery(Guid FiscalPeriodId, Guid TaxProfileId) : IQuery<TaxSettlementPreviewDto>;

public sealed class PreviewTaxSettlementQueryHandler(ITaxPostingRepository postingRepository, ICurrentUserContext currentUser)
    : IRequestHandler<PreviewTaxSettlementQuery, TaxSettlementPreviewDto>
{
    public async Task<TaxSettlementPreviewDto> Handle(PreviewTaxSettlementQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to preview a Tax Settlement.");

        var postings = await postingRepository.GetUnsettledPostedAsync(companyId, request.FiscalPeriodId, request.TaxProfileId, cancellationToken);

        var totalInput = postings.Where(p => p.Direction == TaxDirection.Input).Sum(p => p.TaxAmount);
        var totalOutput = postings.Where(p => p.Direction == TaxDirection.Output).Sum(p => p.TaxAmount);

        return new TaxSettlementPreviewDto(
            request.FiscalPeriodId, request.TaxProfileId, totalInput, totalOutput, totalOutput - totalInput,
            postings.Select(p => p.Id).ToList());
    }
}
