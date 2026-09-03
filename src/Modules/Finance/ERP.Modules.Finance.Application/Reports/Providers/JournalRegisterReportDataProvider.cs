using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Reports.Providers;

/// <summary>Financial Reports sprint - registers the Journal sprint's own existing Journal Register read
/// (GetJournalRegisterQuery, unmodified) as an exportable/schedulable Reporting Engine report
/// (docs/specifications/usecases/finance/FinancialReports.md). No prior sprint registered a provider for
/// this query, unlike Trial Balance/Income Statement Summary which already existed for other purposes.</summary>
public sealed class JournalRegisterReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.JournalRegister";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Journal Register";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("JournalEntryId", "Journal Entry Id", "string"),
            new("PostingDate", "Posting Date", "date"),
            new("Description", "Description", "string"),
            new("JournalType", "Journal Type", "string"),
            new("Status", "Status", "string"),
            new("TotalDebit", "Total Debit", "decimal"),
            new("TotalCredit", "Total Credit", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report."),
            new("journalType", ReportParameterType.String, Required: false, "Optional Journal Type filter.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceJournalEntryRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Journal Entry data.");
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        parameters.TryGetValue("journalType", out var journalType);

        var register = await sender.Send(
            new GetJournalRegisterQuery(currentUser.RequireCompanyId(), fiscalPeriodId, null, null, journalType, null, null), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var row in register.Rows)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["JournalEntryId"] = row.Id,
                ["PostingDate"] = row.PostingDate,
                ["Description"] = row.Description,
                ["JournalType"] = row.JournalType,
                ["Status"] = row.Status,
                ["TotalDebit"] = row.TotalDebit,
                ["TotalCredit"] = row.TotalCredit,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["JournalEntryId"] = null,
            ["PostingDate"] = null,
            ["Description"] = "Total",
            ["JournalType"] = null,
            ["Status"] = null,
            ["TotalDebit"] = register.TotalDebit,
            ["TotalCredit"] = register.TotalCredit,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "JournalEntryId", "PostingDate", "Description", "JournalType", "Status", "TotalDebit", "TotalCredit", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
