using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementStatus;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetTaxPositionSummary;

/// <summary>Financial Dashboard sprint - company-wide Tax position for one Fiscal Period: every distinct Tax
/// Profile the Company has an Active TaxAccountMapping for, compared through the existing
/// GetTaxSettlementStatusQuery (reused unchanged) to report Input/Output/Net tax, summed to totals. A Tax
/// Profile with no Settlement yet for this Period contributes zero (TaxSettlementStatusDto.HasSettlement ==
/// false), never an error.
///
/// Deviation from spec's own assumption: ITaxAccountMappingRepository exposes no "list all mappings for
/// company" method (only GetById/GetActive(single, by profile+direction)/Exists/Add/Update) - the existing
/// read surface for listing is SearchTaxAccountMappingsQuery (an ITaxAccountMappingSearchReadStore-backed
/// query), dispatched via ISender here.</summary>
public sealed record GetTaxPositionSummaryQuery(Guid FiscalPeriodId) : IQuery<TaxPositionSummaryDto>;

public sealed class GetTaxPositionSummaryQueryHandler(ISender sender, ICurrentUserContext currentUser)
    : IRequestHandler<GetTaxPositionSummaryQuery, TaxPositionSummaryDto>
{
    private const int PageSize = 200;

    public async Task<TaxPositionSummaryDto> Handle(GetTaxPositionSummaryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var taxProfileIds = new HashSet<Guid>();
        var page = 1;
        while (true)
        {
            var pageResult = await sender.Send(
                new SearchTaxAccountMappingsQuery(companyId, new PagedQueryParameters { Page = page, PageSize = PageSize }, null, true),
                cancellationToken);

            foreach (var mapping in pageResult.Items)
            {
                taxProfileIds.Add(mapping.TaxProfileId);
            }

            if (page * PageSize >= pageResult.TotalCount)
            {
                break;
            }

            page++;
        }

        var lines = new List<TaxPositionLineDto>();
        foreach (var taxProfileId in taxProfileIds)
        {
            var status = await sender.Send(new GetTaxSettlementStatusQuery(request.FiscalPeriodId, taxProfileId), cancellationToken);
            if (!status.HasSettlement)
            {
                continue;
            }

            lines.Add(new TaxPositionLineDto(taxProfileId, status.TotalInputTax ?? 0m, status.TotalOutputTax ?? 0m, status.NetAmount ?? 0m));
        }

        return new TaxPositionSummaryDto(
            request.FiscalPeriodId, lines, lines.Sum(l => l.InputTax), lines.Sum(l => l.OutputTax), lines.Sum(l => l.NetTax));
    }
}
