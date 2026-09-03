using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetCashBalanceSummary;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>
/// Financial Dashboard sprint - registers Cash's own company-wide balance roll-up (GetCashBalanceSummaryQuery)
/// into the generic Dashboard Framework/Reporting Engine, following AuditLogReportDataProvider's own
/// reference-implementation shape exactly. Company scoping comes exclusively from ICurrentUserContext.
/// CompanyId - the tenantId GetDataAsync receives is never used for Finance scoping (Financial Dashboard
/// sprint's own CRITICAL requirement), and widget parameters can never supply a companyId.
///
/// Permission is re-checked here even though the underlying GetCashBalanceSummaryQuery/GetCashBalanceQuery
/// enforce none of their own (Finance query handlers only ever gate access at the API controller
/// [Authorize] level) - dispatching through ISender bypasses that controller entirely, so this provider is
/// the only remaining permission checkpoint (defense in depth, see
/// FinancePermissionCodes.FinanceDashboardRead's own doc comment for why the literal string is duplicated
/// here rather than referencing ERP.Modules.Finance.Api.Authorization.FinancePermissions directly).
/// </summary>
public sealed class CashBalanceReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.CashBalance";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Cash Balance";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("CashAccountId", "Cash Account Id", "string"),
            new("AccountCode", "Account Code", "string"),
            new("AccountName", "Account Name", "string"),
            new("CurrentBalance", "Current Balance", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        return Task.FromResult(new ReportProviderSchema(columns, []));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceCashAccountRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Cash Account data.");
        }

        var summary = await sender.Send(new GetCashBalanceSummaryQuery(), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var account in summary.Accounts)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["CashAccountId"] = account.CashAccountId,
                ["AccountCode"] = account.AccountCode,
                ["AccountName"] = account.AccountName,
                ["CurrentBalance"] = account.CurrentBalance,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["CashAccountId"] = null,
            ["AccountCode"] = null,
            ["AccountName"] = "Total",
            ["CurrentBalance"] = summary.TotalBalance,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "CashAccountId", "AccountCode", "AccountName", "CurrentBalance", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
