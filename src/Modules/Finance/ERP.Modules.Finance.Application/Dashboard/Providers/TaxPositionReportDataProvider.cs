using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetTaxPositionSummary;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Tax Posting's own company-wide position roll-up
/// (GetTaxPositionSummaryQuery). Requires "fiscalPeriodId" as a widget parameter.</summary>
public sealed class TaxPositionReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.TaxPosition";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Tax Position";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("TaxProfileId", "Tax Profile Id", "string"),
            new("InputTax", "Input Tax", "decimal"),
            new("OutputTax", "Output Tax", "decimal"),
            new("NetTax", "Net Tax", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report Tax Position for.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceTaxSettlementRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Tax Settlement data.");
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        var summary = await sender.Send(new GetTaxPositionSummaryQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var line in summary.Profiles)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["TaxProfileId"] = line.TaxProfileId,
                ["InputTax"] = line.InputTax,
                ["OutputTax"] = line.OutputTax,
                ["NetTax"] = line.NetTax,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["TaxProfileId"] = null,
            ["InputTax"] = summary.TotalInputTax,
            ["OutputTax"] = summary.TotalOutputTax,
            ["NetTax"] = summary.TotalNetTax,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "TaxProfileId", "InputTax", "OutputTax", "NetTax", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
