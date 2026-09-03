using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBankBalanceSummary;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Bank's own company-wide balance roll-up
/// (GetBankBalanceSummaryQuery). See CashBalanceReportDataProvider's own doc comment for the shared
/// company-scoping/permission-recheck reasoning.</summary>
public sealed class BankBalanceReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.BankBalance";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Bank Balance";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("BankAccountId", "Bank Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("CurrentBalance", "Current Balance", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        return Task.FromResult(new ReportProviderSchema(columns, []));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceBankAccountRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Bank Account data.");
        }

        var summary = await sender.Send(new GetBankBalanceSummaryQuery(), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var account in summary.Accounts)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["BankAccountId"] = account.BankAccountId,
                ["AccountCode"] = account.AccountCode,
                ["AccountName"] = account.AccountName,
                ["CurrentBalance"] = account.CurrentBalance,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["BankAccountId"] = null,
            ["AccountCode"] = null,
            ["AccountName"] = "Total",
            ["CurrentBalance"] = summary.TotalBalance,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "BankAccountId", "AccountCode", "AccountName", "CurrentBalance", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
