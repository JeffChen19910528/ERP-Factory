namespace ERP.Modules.ImportExport.Application.ImportBatches.Dtos;

public sealed record ImportBatchRowDto(int RowNumber, string Operation, string? EntityId, string? ErrorMessage, bool IsRolledBack, string? RollbackErrorMessage);

public sealed record ImportBatchDto(
    Guid Id,
    string EntityKey,
    string OriginalFileName,
    string Format,
    string Status,
    Guid RequestedBy,
    string RequestedByName,
    DateTimeOffset UploadedAt,
    DateTimeOffset? ValidatedAt,
    int TotalRowCount,
    int ValidRowCount,
    int InvalidRowCount,
    DateTimeOffset? CommittedAt,
    int CommittedRowCount,
    int FailedRowCount,
    DateTimeOffset? RolledBackAt,
    string? ErrorMessage,
    IReadOnlyList<ImportBatchRowDto> Rows);
