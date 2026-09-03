namespace ERP.Modules.Reporting.Application.Providers;

/// <summary>
/// The plugin extension point of the Reporting Engine. Any current or future module registers its own
/// implementation (in its own AddXModule DI extension, e.g. `services.AddSalesReportProviders()`) without
/// the Reporting module ever referencing that module. Reporting Engine itself implements exactly one:
/// AuditLogReportDataProvider (ProviderKey "Core.AuditLog"), used only to prove the engine end-to-end
/// against a platform/Core data source, not a business one.
///
/// Deliberately NOT a raw-SQL or dynamic-expression surface: GetDataAsync receives only a flat
/// string-keyed parameter dictionary (already validated against GetSchemaAsync's declared parameter list
/// by the Application layer before this is ever called) and must return the generic ReportDataResult
/// shape - implementations query through their own module's existing repositories/query handlers, never
/// through a string-built query.
/// </summary>
public interface IReportDataProvider
{
    /// <summary>Stable, unique key a ReportDefinition references (e.g. "Core.AuditLog", "Sales.OrderLines").</summary>
    string ProviderKey { get; }

    /// <summary>Human-readable name shown in the report-definition editor's provider picker.</summary>
    string DisplayName { get; }

    /// <summary>Declares the columns this provider can return and the parameters it accepts, for admin-time validation.</summary>
    Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default);

    /// <summary>Executes the report for the given already-validated parameters and returns tabular data.</summary>
    Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default);
}
