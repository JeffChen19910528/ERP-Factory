using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetCashFlowStatement;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Reports.Providers;

/// <summary>Financial Reports sprint - registers the new authoritative GetCashFlowStatementQuery (Indirect
/// Method, computed entirely from already-posted LedgerBalance data) as an exportable/schedulable Reporting
/// Engine report (docs/specifications/usecases/finance/FinancialReports.md).</summary>
public sealed class CashFlowStatementReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.CashFlowStatement";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Cash Flow Statement";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("AccountId", "Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("AccountCategory", "Account Category", "string"),
            new("CashEffect", "Cash Effect", "decimal"),
            new("Section", "Section", "string"),
            new("RowKind", "Row Kind", "string")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report.")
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

        var statement = await sender.Send(new GetCashFlowStatementQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        rows.Add(LineRow(null, null, "Net Income", null, statement.NetIncome, "Operating", "StartingRow"));

        foreach (var line in statement.OperatingLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountCategory, line.CashEffect, "Operating", "MovementLine"));
        }

        foreach (var line in statement.InvestingLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountCategory, line.CashEffect, "Investing", "MovementLine"));
        }

        foreach (var line in statement.FinancingLines)
        {
            rows.Add(LineRow(line.AccountId, line.AccountCode, line.AccountName, line.AccountCategory, line.CashEffect, "Financing", "MovementLine"));
        }

        rows.Add(LineRow(null, null, "Total Operating", null, statement.TotalOperating, "Operating", "SectionTotal"));
        rows.Add(LineRow(null, null, "Total Investing", null, statement.TotalInvesting, "Investing", "SectionTotal"));
        rows.Add(LineRow(null, null, "Total Financing", null, statement.TotalFinancing, "Financing", "SectionTotal"));
        rows.Add(LineRow(null, null, "Net Change In Cash", null, statement.NetChangeInCash, null, "TotalRow"));
        rows.Add(LineRow(null, null, "Actual Cash Change", null, statement.ActualCashChange, null, "TotalRow"));
        rows.Add(LineRow(null, null, "Is Reconciled", null, statement.IsReconciled ? 1m : 0m, null, "ReconciliationFlag"));

        var columns = new[] { "AccountId", "AccountCode", "AccountName", "AccountCategory", "CashEffect", "Section", "RowKind" };
        return new ReportDataResult(columns, rows);
    }

    private static IReadOnlyDictionary<string, object?> LineRow(
        Guid? accountId, string? accountCode, string accountName, string? accountCategory, decimal cashEffect, string? section, string rowKind) =>
        new Dictionary<string, object?>
        {
            ["AccountId"] = accountId,
            ["AccountCode"] = accountCode,
            ["AccountName"] = accountName,
            ["AccountCategory"] = accountCategory,
            ["CashEffect"] = cashEffect,
            ["Section"] = section,
            ["RowKind"] = rowKind
        };
}
