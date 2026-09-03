namespace ERP.Modules.ImportExport.Domain.ImportBatches;

/// <summary>
/// What actually happened to one row during Commit. Only <see cref="Created"/> rows are reversible by
/// <c>RollbackImportBatchCommand</c> in this pass - see ImportBatch.RollBack's doc comment and the
/// module README's "rollback scope" section for exactly why Updated is not.
/// </summary>
public enum ImportRowOperation
{
    Created = 1,
    Updated = 2,
    Failed = 3,
    Skipped = 4
}
