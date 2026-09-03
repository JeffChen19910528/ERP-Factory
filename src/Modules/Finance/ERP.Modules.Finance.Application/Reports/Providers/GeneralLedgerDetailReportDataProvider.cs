using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Reports.Providers;

/// <summary>Financial Reports sprint - registers the new authoritative GetGeneralLedgerDetailQuery (one
/// Account's own transaction-level detail across one Fiscal Period, with a running balance) as an
/// exportable/schedulable Reporting Engine report (docs/specifications/usecases/finance/FinancialReports.md).
/// The only Reports provider requiring two parameters - AccountId and FiscalPeriodId, since Trial Balance/
/// Balance Sheet/Cash Flow Statement/Journal Register are all Company-wide-per-Period, this one is
/// Account-specific.</summary>
public sealed class GeneralLedgerDetailReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.GeneralLedgerDetail";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - General Ledger Detail";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("JournalEntryId", "Journal Entry Id", "string"),
            new("PostingDate", "Posting Date", "date"),
            new("JournalType", "Journal Type", "string"),
            new("Description", "Description", "string"),
            new("DebitAmount", "Debit Amount", "decimal"),
            new("CreditAmount", "Credit Amount", "decimal"),
            new("RunningBalance", "Running Balance", "decimal")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("accountId", ReportParameterType.String, Required: true, "The Account to report."),
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceJournalEntryRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Journal Entry data.");
        }

        if (!parameters.TryGetValue("accountId", out var accountIdRaw) || !Guid.TryParse(accountIdRaw, out var accountId))
        {
            throw new ArgumentException("A valid accountId parameter is required.", nameof(parameters));
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        var detail = await sender.Send(new GetGeneralLedgerDetailQuery(accountId, fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var row in detail.Rows)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["JournalEntryId"] = row.JournalEntryId,
                ["PostingDate"] = row.PostingDate,
                ["JournalType"] = row.JournalType,
                ["Description"] = row.Description,
                ["DebitAmount"] = row.DebitAmount,
                ["CreditAmount"] = row.CreditAmount,
                ["RunningBalance"] = row.RunningBalance
            });
        }

        var columns = new[] { "JournalEntryId", "PostingDate", "JournalType", "Description", "DebitAmount", "CreditAmount", "RunningBalance" };
        return new ReportDataResult(columns, rows);
    }
}
