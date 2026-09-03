using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers the new authoritative GetIncomeStatementSummaryQuery
/// (Revenue/Expense roll-up over LedgerBalance). Requires "fiscalPeriodId" as a widget parameter.</summary>
public sealed class IncomeStatementSummaryReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.IncomeStatementSummary";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Income Statement Summary";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("AccountId", "Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("AccountGroup", "Account Group", "string"),
            new("Amount", "Amount", "decimal"),
            new("RowKind", "Row Kind", "string")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to summarize.")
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

        var summary = await sender.Send(new GetIncomeStatementSummaryQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var line in summary.RevenueLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountGroup, line.Amount, "RevenueLine"));
        }

        foreach (var line in summary.ExpenseLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountGroup, line.Amount, "ExpenseLine"));
        }

        rows.Add(LineRow(null, null, "Total Revenue", "Revenue", summary.TotalRevenue, "TotalRow"));
        rows.Add(LineRow(null, null, "Total Expense", "Expense", summary.TotalExpense, "TotalRow"));
        rows.Add(LineRow(null, null, "Net Profit", null, summary.NetProfit, "TotalRow"));

        var columns = new[] { "AccountId", "AccountCode", "AccountName", "AccountGroup", "Amount", "RowKind" };
        return new ReportDataResult(columns, rows);
    }

    private static IReadOnlyDictionary<string, object?> LineRow(
        Guid? accountId, string? accountCode, string? accountName, string? accountGroup, decimal amount, string rowKind) =>
        new Dictionary<string, object?>
        {
            ["AccountId"] = accountId,
            ["AccountCode"] = accountCode,
            ["AccountName"] = accountName,
            ["AccountGroup"] = accountGroup,
            ["Amount"] = amount,
            ["RowKind"] = rowKind
        };
}
