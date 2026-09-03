using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ImportBatches;

/// <summary>
/// Owned child entity - the rollback ledger. One row per parsed data row that was actually attempted
/// during Commit (rows that failed Validation are never committed and never appear here). EntityId is a
/// provider-defined opaque string (e.g. "{roleId}:{permissionCode}" for the demo provider) since
/// ImportExport has no knowledge of any target module's real key shape.
/// </summary>
public sealed class ImportBatchRow : Entity<Guid>
{
    public Guid ImportBatchId { get; private set; }

    public int RowNumber { get; private set; }

    public ImportRowOperation Operation { get; private set; }

    public string? EntityId { get; private set; }

    public string? ErrorMessage { get; private set; }

    public bool IsRolledBack { get; private set; }

    public string? RollbackErrorMessage { get; private set; }

    private ImportBatchRow()
    {
    }

    internal ImportBatchRow(Guid importBatchId, int rowNumber, ImportRowOperation operation, string? entityId, string? errorMessage)
        : base(Guid.NewGuid())
    {
        ImportBatchId = importBatchId;
        RowNumber = rowNumber;
        Operation = operation;
        EntityId = entityId;
        ErrorMessage = errorMessage;
    }

    internal void MarkRolledBack() => IsRolledBack = true;

    internal void MarkRollbackFailed(string errorMessage) => RollbackErrorMessage = errorMessage;
}
