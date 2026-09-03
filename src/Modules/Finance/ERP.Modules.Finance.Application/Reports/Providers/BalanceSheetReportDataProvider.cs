using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetBalanceSheet;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Reports.Providers;

/// <summary>Financial Reports sprint - registers the new authoritative GetBalanceSheetQuery (Asset/
/// Liability/Equity as-of-Period snapshot over LedgerBalance) as an exportable/schedulable Reporting Engine
/// report (docs/specifications/usecases/finance/FinancialReports.md).</summary>
public sealed class BalanceSheetReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.BalanceSheet";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Balance Sheet";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("AccountId", "Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("AccountGroup", "Account Group", "string"),
            new("ClosingBalance", "Closing Balance", "decimal"),
            new("RowKind", "Row Kind", "string")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report as of.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceLedgerBalanceRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Ledger Balance data.");
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        var balanceSheet = await sender.Send(new GetBalanceSheetQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var line in balanceSheet.AssetLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountGroup, line.ClosingBalance, "AssetLine"));
        }

        foreach (var line in balanceSheet.LiabilityLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountGroup, line.ClosingBalance, "LiabilityLine"));
        }

        foreach (var line in balanceSheet.EquityLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountGroup, line.ClosingBalance, "EquityLine"));
        }

        rows.Add(LineRow(null, null, "Total Assets", null, balanceSheet.TotalAssets, "TotalRow"));
        rows.Add(LineRow(null, null, "Total Liabilities", null, balanceSheet.TotalLiabilities, "TotalRow"));
        rows.Add(LineRow(null, null, "Total Equity", null, balanceSheet.TotalEquity, "TotalRow"));

        var columns = new[] { "AccountId", "AccountCode", "AccountName", "AccountGroup", "ClosingBalance", "RowKind" };
        return new ReportDataResult(columns, rows);
    }

    private static IReadOnlyDictionary<string, object?> LineRow(
        Guid? accountId, string? accountCode, string accountName, string? accountGroup, decimal closingBalance, string rowKind) =>
        new Dictionary<string, object?>
        {
            ["AccountId"] = accountId,
            ["AccountCode"] = accountCode,
            ["AccountName"] = accountName,
            ["AccountGroup"] = accountGroup,
            ["ClosingBalance"] = closingBalance,
            ["RowKind"] = rowKind
        };
}
