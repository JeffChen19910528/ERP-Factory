using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Queries.GetFixedAssetSummary;

/// <summary>Financial Dashboard sprint - company-wide Fixed Asset position: every InService ("active") Fixed
/// Asset's own CapitalizedCost as its total cost, joined to its Accumulated Depreciation as of
/// <see cref="AsOfDate"/> (reused unchanged from IAccumulatedDepreciationQuery), never reimplementing the
/// depreciation calculation itself. NetBookValue = TotalCost - TotalAccumulatedDepreciation.
///
/// Deviation from spec's own assumption: IFixedAssetRepository exposes no "list active by company" method
/// (only GetById/GetByWorkflowInstanceId/ExistsWithNumberInCompany/CountPendingTransactionsByPeriod/Add/
/// Update) - the existing read surface for listing is SearchFixedAssetsQuery (an
/// IFixedAssetSearchReadStore-backed query), which this handler dispatches via ISender instead, exactly the
/// way GetBudgetRollupQuery/GetTaxPositionSummaryQuery reuse other existing queries.</summary>
public sealed record GetFixedAssetSummaryQuery(DateOnly? AsOfDate) : IQuery<FixedAssetSummaryDto>;

public sealed class GetFixedAssetSummaryQueryHandler(ISender sender, IAccumulatedDepreciationQuery accumulatedDepreciationQuery, ICurrentUserContext currentUser)
    : IRequestHandler<GetFixedAssetSummaryQuery, FixedAssetSummaryDto>
{
    private const int PageSize = 200;

    public async Task<FixedAssetSummaryDto> Handle(GetFixedAssetSummaryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();
        var asOfDate = request.AsOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var lines = new List<FixedAssetSummaryLineDto>();
        var page = 1;
        while (true)
        {
            var pageResult = await sender.Send(
                new SearchFixedAssetsQuery(companyId, new PagedQueryParameters { Page = page, PageSize = PageSize }, null, "InService", null),
                cancellationToken);

            foreach (var asset in pageResult.Items)
            {
                var accumulatedDepreciation = await accumulatedDepreciationQuery.GetAsOfAsync(companyId, asset.Id, asOfDate, cancellationToken);
                var totalCost = asset.CapitalizedCostAsPosted ?? asset.CapitalizedCost;
                lines.Add(new FixedAssetSummaryLineDto(asset.Id, asset.AssetNumber, asset.AssetName, totalCost, accumulatedDepreciation, totalCost - accumulatedDepreciation));
            }

            if (page * PageSize >= pageResult.TotalCount)
            {
                break;
            }

            page++;
        }

        var totalCostSum = lines.Sum(l => l.TotalCost);
        var totalDepreciationSum = lines.Sum(l => l.AccumulatedDepreciation);

        return new FixedAssetSummaryDto(lines, lines.Count, totalCostSum, totalDepreciationSum, totalCostSum - totalDepreciationSum);
    }
}
