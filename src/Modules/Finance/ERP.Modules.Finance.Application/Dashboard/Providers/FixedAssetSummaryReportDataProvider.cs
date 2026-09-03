using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetFixedAssetSummary;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Fixed Asset's own company-wide summary
/// (GetFixedAssetSummaryQuery). Accepts an optional "asOfDate" widget parameter (defaults to today).</summary>
public sealed class FixedAssetSummaryReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.FixedAssetSummary";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Fixed Asset Summary";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("FixedAssetId", "Fixed Asset Id", "string"),
            new("AssetNumber", "Asset Number", "string"),
            new("AssetName", "Asset Name", "string"),
            new("TotalCost", "Total Cost", "decimal"),
            new("AccumulatedDepreciation", "Accumulated Depreciation", "decimal"),
            new("NetBookValue", "Net Book Value", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("asOfDate", ReportParameterType.Date, Required: false, "Accumulated Depreciation as-of date; defaults to today.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceFixedAssetRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Fixed Asset data.");
        }

        DateOnly? asOfDate = parameters.TryGetValue("asOfDate", out var asOfRaw) && DateOnly.TryParse(asOfRaw, out var parsedAsOf)
            ? parsedAsOf
            : null;

        var summary = await sender.Send(new GetFixedAssetSummaryQuery(asOfDate), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var asset in summary.Assets)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["FixedAssetId"] = asset.FixedAssetId,
                ["AssetNumber"] = asset.AssetNumber,
                ["AssetName"] = asset.AssetName,
                ["TotalCost"] = asset.TotalCost,
                ["AccumulatedDepreciation"] = asset.AccumulatedDepreciation,
                ["NetBookValue"] = asset.NetBookValue,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["FixedAssetId"] = null,
            ["AssetNumber"] = null,
            ["AssetName"] = $"Total ({summary.AssetCount} assets)",
            ["TotalCost"] = summary.TotalCost,
            ["AccumulatedDepreciation"] = summary.TotalAccumulatedDepreciation,
            ["NetBookValue"] = summary.TotalNetBookValue,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "FixedAssetId", "AssetNumber", "AssetName", "TotalCost", "AccumulatedDepreciation", "NetBookValue", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
