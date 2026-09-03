using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;
using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Accounts Receivable's own existing Aging read
/// (GetAccountsReceivableAgingQuery, unmodified). CompanyId is always the caller's own
/// ICurrentUserContext.CompanyId, never any widget-supplied parameter (see CashBalanceReportDataProvider's
/// own doc comment for the shared reasoning); only "asOfDate" is an accepted widget parameter, defaulting to
/// today.</summary>
public sealed class AccountsReceivableAgingReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.AccountsReceivableAging";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Accounts Receivable Aging";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("CustomerId", "Customer Id", "string"),
            new("Current", "Current", "decimal"),
            new("Days1To30", "1-30 Days", "decimal"),
            new("Days31To60", "31-60 Days", "decimal"),
            new("Days61To90", "61-90 Days", "decimal"),
            new("Days90Plus", "90+ Days", "decimal"),
            new("Total", "Total", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("asOfDate", ReportParameterType.Date, Required: false, "Aging as-of date; defaults to today.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceAccountsReceivableRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Accounts Receivable data.");
        }

        var companyId = currentUser.RequireCompanyId();
        var asOfDate = parameters.TryGetValue("asOfDate", out var asOfRaw) && DateOnly.TryParse(asOfRaw, out var parsedAsOf)
            ? parsedAsOf
            : DateOnly.FromDateTime(DateTime.UtcNow);

        var aging = await sender.Send(new GetAccountsReceivableAgingQuery(companyId, asOfDate), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var row in aging.Rows)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["CustomerId"] = row.CustomerId,
                ["Current"] = row.Current,
                ["Days1To30"] = row.Days1To30,
                ["Days31To60"] = row.Days31To60,
                ["Days61To90"] = row.Days61To90,
                ["Days90Plus"] = row.Days90Plus,
                ["Total"] = row.Total,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["CustomerId"] = null,
            ["Current"] = null,
            ["Days1To30"] = null,
            ["Days31To60"] = null,
            ["Days61To90"] = null,
            ["Days90Plus"] = null,
            ["Total"] = aging.Total,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "CustomerId", "Current", "Days1To30", "Days31To60", "Days61To90", "Days90Plus", "Total", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
