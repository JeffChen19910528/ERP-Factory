namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;

public sealed record WarehouseTaskDto(
    Guid Id,
    string TaskType,
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    string? LotNumber,
    string? BatchNumber,
    string? SerialNumbers,
    Guid? SourceBinId,
    Guid? DestinationBinId,
    string Priority,
    string Status,
    Guid? AssignedToUserId,
    string? AssignedToUserName,
    string? SourceReferenceType,
    Guid? SourceReferenceId,
    string? Remark);

public sealed record WarehouseTaskHistoryEntryDto(Guid Id, string EventType, string Description, DateTimeOffset OccurredAt);
