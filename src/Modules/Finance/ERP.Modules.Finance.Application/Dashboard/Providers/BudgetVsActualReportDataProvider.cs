using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBudgetRollup;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Budget's own company-wide roll-up (GetBudgetRollupQuery).
/// Requires "fiscalPeriodId" as a widget parameter.</summary>
public sealed class BudgetVsActualReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.BudgetVsActual";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Budget vs Actual";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("BudgetDefinitionId", "Budget Definition Id", "string"),
            new("BudgetDefinitionName", "Budget Definition Name", "string"),
            new("BudgetAmount", "Budget Amount", "decimal"),
            new("ActualAmount", "Actual Amount", "decimal"),
            new("VarianceAmount", "Variance Amount", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to compare Budget against Actual for.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceBudgetRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Budget data.");
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        var rollup = await sender.Send(new GetBudgetRollupQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var line in rollup.Definitions)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["BudgetDefinitionId"] = line.BudgetDefinitionId,
                ["BudgetDefinitionName"] = line.BudgetDefinitionName,
                ["BudgetAmount"] = line.BudgetAmount,
                ["ActualAmount"] = line.ActualAmount,
                ["VarianceAmount"] = line.VarianceAmount,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["BudgetDefinitionId"] = null,
            ["BudgetDefinitionName"] = "Total",
            ["BudgetAmount"] = rollup.TotalBudgetAmount,
            ["ActualAmount"] = rollup.TotalActualAmount,
            ["VarianceAmount"] = rollup.TotalVarianceAmount,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "BudgetDefinitionId", "BudgetDefinitionName", "BudgetAmount", "ActualAmount", "VarianceAmount", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
