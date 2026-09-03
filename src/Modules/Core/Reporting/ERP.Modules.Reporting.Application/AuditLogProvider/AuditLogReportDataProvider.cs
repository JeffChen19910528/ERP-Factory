using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using MediatR;

namespace ERP.Modules.Reporting.Application.AuditLogProvider;

/// <summary>
/// The Reporting Engine's one demonstration data provider, proving the plugin architecture end-to-end
/// against a platform/Core data source (Audit Log) rather than any business module.
///
/// Module-boundary reasoning (docs/standards/module-boundary-standard.md): Audit is listed as a Core
/// module "referenced by all modules." Reporting is itself a new Core module. Rather than reaching into
/// Audit's persistence directly (forbidden - "direct database access is forbidden") or going over HTTP the
/// way Sales calls Master Data's read APIs cross-bounded-context, this provider takes a direct project
/// reference to Audit's *Application* layer and dispatches its existing public query
/// (SearchAuditLogsQuery) through the same in-process MediatR ISender every command/query in this
/// monorepo already uses. This is strictly narrower than a raw SQL/repository dependency: it only ever
/// calls Audit's own validated, paginated read surface, exactly as if it were any other consumer of that
/// query (e.g. Audit's own controller). No SQL, no dynamic expression, no direct DbContext/table access.
/// The HTTP pattern is reserved for cross-bounded-context reads (e.g. Sales -> Master Data) where the
/// modules may not even share a deployment; two Core modules living in the same Host process do not need
/// that indirection.
/// </summary>
public sealed class AuditLogReportDataProvider(ISender sender) : IReportDataProvider
{
    public const string Key = "Core.AuditLog";

    public string ProviderKey => Key;

    public string DisplayName => "Core - Audit Log";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("ActorName", "Actor", "string"),
            new("ModuleName", "Module", "string"),
            new("EntityName", "Entity", "string"),
            new("EntityId", "Entity Id", "string"),
            new("Action", "Action", "string"),
            new("OccurredAt", "Occurred At", "datetime")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("moduleName", ReportParameterType.String, Required: false, "Filter by the module name that raised the audit entry."),
            new("entityName", ReportParameterType.String, Required: false, "Filter by entity type name."),
            new("entityId", ReportParameterType.String, Required: false, "Filter by a specific entity id."),
            new("fromDate", ReportParameterType.Date, Required: false, "Only include entries occurring on or after this date."),
            new("toDate", ReportParameterType.Date, Required: false, "Only include entries occurring on or before this date.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        parameters.TryGetValue("moduleName", out var moduleName);
        parameters.TryGetValue("entityName", out var entityName);
        parameters.TryGetValue("entityId", out var entityId);

        DateOnly? fromDate = parameters.TryGetValue("fromDate", out var fromRaw) && DateOnly.TryParse(fromRaw, out var parsedFrom) ? parsedFrom : null;
        DateOnly? toDate = parameters.TryGetValue("toDate", out var toRaw) && DateOnly.TryParse(toRaw, out var parsedTo) ? parsedTo : null;

        const int pageSize = 200;
        var page = 1;
        var rows = new List<IReadOnlyDictionary<string, object?>>();

        while (true)
        {
            var pageResult = await sender.Send(
                new SearchAuditLogsQuery(tenantId, moduleName, entityName, entityId, new PagedQueryParameters { Page = page, PageSize = pageSize }),
                cancellationToken);

            foreach (var entry in pageResult.Items)
            {
                if (fromDate is not null && DateOnly.FromDateTime(entry.OccurredAt.UtcDateTime) < fromDate)
                {
                    continue;
                }

                if (toDate is not null && DateOnly.FromDateTime(entry.OccurredAt.UtcDateTime) > toDate)
                {
                    continue;
                }

                rows.Add(new Dictionary<string, object?>
                {
                    ["ActorName"] = entry.ActorName,
                    ["ModuleName"] = entry.ModuleName,
                    ["EntityName"] = entry.EntityName,
                    ["EntityId"] = entry.EntityId,
                    ["Action"] = entry.Action,
                    ["OccurredAt"] = entry.OccurredAt.UtcDateTime
                });
            }

            if (page * pageSize >= pageResult.TotalCount)
            {
                break;
            }

            page++;
        }

        var columns = new[] { "ActorName", "ModuleName", "EntityName", "EntityId", "Action", "OccurredAt" };
        return new ReportDataResult(columns, rows);
    }
}
