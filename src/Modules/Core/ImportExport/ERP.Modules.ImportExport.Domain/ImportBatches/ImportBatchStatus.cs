namespace ERP.Modules.ImportExport.Domain.ImportBatches;

/// <summary>
/// Uploaded -> Validated -> Committed -> RolledBack is the happy path. Failed is reachable from
/// Uploaded (malformed file / wrong column schema) or from Validated/Committed (the commit process
/// itself threw before any row could be attempted - individual row failures during a Committed batch do
/// NOT move the whole batch to Failed, they are recorded per-row on <see cref="ImportBatchRow"/> instead,
/// per the task's "record exactly how many succeeded" requirement).
/// </summary>
public enum ImportBatchStatus
{
    Uploaded = 1,
    Validated = 2,
    Committed = 3,
    Failed = 4,
    RolledBack = 5
}
