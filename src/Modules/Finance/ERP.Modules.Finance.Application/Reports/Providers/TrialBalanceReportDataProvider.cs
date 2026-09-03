using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.LedgerBalances.Queries.GetTrialBalance;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Reports.Providers;

/// <summary>Financial Reports sprint - registers General Ledger's own existing Trial Balance read
/// (GetTrialBalanceQuery, unmodified) as an exportable/schedulable Reporting Engine report
/// (docs/specifications/usecases/finance/FinancialReports.md).</summary>
public sealed class TrialBalanceReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.TrialBalance";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Trial Balance";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("AccountId", "Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("AccountGroup", "Account Group", "string"),
            new("PeriodDebitTotal", "Period Debit Total", "decimal"),
            new("PeriodCreditTotal", "Period Credit Total", "decimal"),
            new("ClosingBalance", "Closing Balance", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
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

        var trialBalance = await sender.Send(new GetTrialBalanceQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var row in trialBalance.Rows)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["AccountId"] = row.AccountId,
                ["AccountCode"] = row.AccountCode,
                ["AccountName"] = row.AccountName,
                ["AccountGroup"] = row.AccountGroup,
                ["PeriodDebitTotal"] = row.PeriodDebitTotal,
                ["PeriodCreditTotal"] = row.PeriodCreditTotal,
                ["ClosingBalance"] = row.ClosingBalance,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["AccountId"] = null,
            ["AccountCode"] = null,
            ["AccountName"] = "Total",
            ["AccountGroup"] = null,
            ["PeriodDebitTotal"] = trialBalance.TotalDebit,
            ["PeriodCreditTotal"] = trialBalance.TotalCredit,
            ["ClosingBalance"] = null,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "AccountId", "AccountCode", "AccountName", "AccountGroup", "PeriodDebitTotal", "PeriodCreditTotal", "ClosingBalance", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
