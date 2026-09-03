namespace ERP.Modules.ImportExport.Application.Providers;

/// <summary>
/// The plugin extension point for the Import pipeline - the harder half of the framework, per the task
/// brief. Any current or future module registers its own implementation from its own AddXModule DI
/// extension without ImportExport ever referencing that module. This module implements exactly one -
/// <c>RolePermissionAssignmentImportProvider</c> - solely to prove the pipeline end-to-end, per the
/// explicit scope boundary in the task brief (no Sales/Inventory/Customer/Product-specific import).
///
/// Deliberately narrow surface: rows arrive as a flat string-keyed dictionary already parsed from the
/// uploaded file by IFileParser; the provider never sees a file stream or raw bytes, and CommitAsync is
/// called once per row so a single row's failure never corrupts rows already committed before it (one
/// aggregate, one transaction per database-standard.md).
/// </summary>
public interface IImportableEntityProvider
{
    /// <summary>Stable, unique key an ImportBatch targets (e.g. "Core.RolePermissionAssignment").</summary>
    string EntityKey { get; }

    /// <summary>Human-readable name shown in the import wizard's target picker.</summary>
    string DisplayName { get; }

    /// <summary>Declares the columns the uploaded file must contain and their required-ness/type, validated against the parsed file's header row before any row-level validation runs.</summary>
    IReadOnlyList<ImportColumnDefinition> Columns { get; }

    /// <summary>The column(s) that together form this entity's natural key, used for both within-file and against-existing-data duplicate detection.</summary>
    IReadOnlyList<string> NaturalKeyColumns { get; }

    /// <summary>
    /// Validates every row's business rules (referential integrity, format, etc.) WITHOUT persisting
    /// anything - the "Validation Report"/"Preview" requirement. Duplicate-within-file detection is
    /// computed by the framework itself from NaturalKeyColumns, not by this method.
    /// </summary>
    Task<IReadOnlyList<ImportRowValidationResult>> ValidateAsync(Guid tenantId, IReadOnlyList<ImportRowData> rows, CancellationToken cancellationToken = default);

    /// <summary>Whether a row with this natural-key value combination already exists in the provider's own persisted data.</summary>
    Task<bool> ExistsAsync(Guid tenantId, IReadOnlyDictionary<string, string?> naturalKeyValues, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists exactly one already-validated row - the only place mutation happens in the entire
    /// pipeline. Implementations perform their own aggregate load/save (their own transaction); a thrown
    /// exception is caught by the framework and recorded as a Failed row outcome, not propagated to abort
    /// the whole batch.
    /// </summary>
    Task<ImportRowCommitResult> CommitRowAsync(Guid tenantId, Guid actorId, ImportRowData row, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reverses one previously Created row, identified by the opaque EntityId CommitRowAsync returned.
    /// Only ever called for rows recorded with Operation == Created - see the module README's rollback
    /// scope for why Updated rows are not reversed in this pass.
    /// </summary>
    Task RollbackCreatedAsync(Guid tenantId, Guid actorId, string entityId, CancellationToken cancellationToken = default);
}
