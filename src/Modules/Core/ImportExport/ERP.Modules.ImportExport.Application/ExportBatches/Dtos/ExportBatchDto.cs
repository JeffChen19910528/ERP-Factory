namespace ERP.Modules.ImportExport.Application.ExportBatches.Dtos;

public sealed record ExportBatchDto(
    Guid Id,
    string EntityKey,
    string Status,
    string Format,
    Guid RequestedBy,
    string RequestedByName,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt,
    bool IsAsync,
    string? ErrorMessage);
