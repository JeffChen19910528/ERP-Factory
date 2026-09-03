using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.SearchExecutionHistory;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using MediatR;

namespace ERP.Modules.Dashboard.Application.ReportExecutionHistoryProvider;

/// <summary>
/// The Dashboard Framework's second demonstration data provider (alongside Reporting's own
/// AuditLogReportDataProvider, reused unchanged), proving the same IReportDataProvider plugin registry
/// backs both a Report and a Dashboard widget with zero duplicated wiring - registering one provider gets
/// a module both capabilities for free, exactly as the brief requires.
///
/// Sources Reporting Engine's own execution history (a platform/Core capability, not a business module) by
/// dispatching Reporting.Application's existing public SearchExecutionHistoryQuery through the shared
/// in-process MediatR ISender, mirroring AuditLogReportDataProvider's own "direct project reference to a
/// Core module's Application layer, dispatched through its own validated public query" pattern exactly.
/// Registered from Dashboard.Application's own DI extension (not Reporting's - Reporting's files are never
/// modified) into the same IReportDataProviderRegistry Reporting Engine's DI already builds, since that
/// registry aggregates whatever IReportDataProvider implementations any module registers, order-independent
/// (ReportDataProviderRegistry resolves its IEnumerable&lt;IReportDataProvider&gt; lazily, on first use, long
/// after every module's own AddXModule() has already run in Program.cs).
/// </summary>
public sealed class ReportExecutionHistoryReportDataProvider(ISender sender) : IReportDataProvider
{
    public const string Key = "Core.ReportExecutionHistory";

    public string ProviderKey => Key;

    public string DisplayName => "Core - Report Execution History";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("ReportDefinitionId", "Report Definition", "string"),
            new("Status", "Status", "string"),
            new("OutputFormat", "Output Format", "string"),
            new("IsScheduled", "Scheduled", "bool"),
            new("RequestedAt", "Requested At", "datetime"),
            new("CompletedAt", "Completed At", "datetime")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("reportDefinitionId", ReportParameterType.String, Required: false, "Filter by a specific report definition id."),
            new("status", ReportParameterType.String, Required: false, "Filter by execution status (Pending/Running/Completed/Failed)."),
            new("fromDate", ReportParameterType.Date, Required: false, "Only include executions requested on or after this date."),
            new("toDate", ReportParameterType.Date, Required: false, "Only include executions requested on or before this date.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        Guid? reportDefinitionId = parameters.TryGetValue("reportDefinitionId", out var reportDefinitionIdRaw) && Guid.TryParse(reportDefinitionIdRaw, out var parsedId)
            ? parsedId
            : null;

        parameters.TryGetValue("status", out var status);

        DateOnly? fromDate = parameters.TryGetValue("fromDate", out var fromRaw) && DateOnly.TryParse(fromRaw, out var parsedFrom) ? parsedFrom : null;
        DateOnly? toDate = parameters.TryGetValue("toDate", out var toRaw) && DateOnly.TryParse(toRaw, out var parsedTo) ? parsedTo : null;

        const int pageSize = 200;
        var page = 1;
        var rows = new List<IReadOnlyDictionary<string, object?>>();

        while (true)
        {
            var pageResult = await sender.Send(
                new SearchExecutionHistoryQuery(tenantId, reportDefinitionId, status, new PagedQueryParameters { Page = page, PageSize = pageSize }),
                cancellationToken);

            foreach (var execution in pageResult.Items)
            {
                if (fromDate is not null && DateOnly.FromDateTime(execution.RequestedAt.UtcDateTime) < fromDate)
                {
                    continue;
                }

                if (toDate is not null && DateOnly.FromDateTime(execution.RequestedAt.UtcDateTime) > toDate)
                {
                    continue;
                }

                rows.Add(new Dictionary<string, object?>
                {
                    ["ReportDefinitionId"] = execution.ReportDefinitionId.ToString(),
                    ["Status"] = execution.Status,
                    ["OutputFormat"] = execution.OutputFormat,
                    ["IsScheduled"] = execution.IsScheduled,
                    ["RequestedAt"] = execution.RequestedAt.UtcDateTime,
                    ["CompletedAt"] = execution.CompletedAt?.UtcDateTime
                });
            }

            if (page * pageSize >= pageResult.TotalCount)
            {
                break;
            }

            page++;
        }

        var columns = new[] { "ReportDefinitionId", "Status", "OutputFormat", "IsScheduled", "RequestedAt", "CompletedAt" };
        return new ReportDataResult(columns, rows);
    }
}
