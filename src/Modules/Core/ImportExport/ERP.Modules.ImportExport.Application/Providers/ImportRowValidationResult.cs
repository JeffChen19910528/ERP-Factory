namespace ERP.Modules.ImportExport.Application.Providers;

/// <summary>
/// One row's validation outcome. IsDuplicateWithinFile is computed by the framework itself (grouping
/// parsed rows by the provider's declared NaturalKeyColumns); IsDuplicateWithExisting is computed by
/// asking the provider's own ExistsAsync, since only the provider/target module knows its own persisted
/// data. A row with either duplicate flag set, or any FieldErrors, is excluded from Commit.
/// </summary>
public sealed record ImportRowValidationResult(int RowNumber, IReadOnlyList<string> FieldErrors, bool IsDuplicateWithinFile, bool IsDuplicateWithExisting)
{
    public bool IsValid => FieldErrors.Count == 0 && !IsDuplicateWithinFile && !IsDuplicateWithExisting;
}

/// <summary>The full validation outcome for one import batch, downloadable as-is via GetValidationReportQuery and projected into an error-only file via GetErrorReportQuery.</summary>
public sealed record ImportValidationReport(int TotalRowCount, int ValidRowCount, int InvalidRowCount, IReadOnlyList<ImportRowValidationResult> Rows);
