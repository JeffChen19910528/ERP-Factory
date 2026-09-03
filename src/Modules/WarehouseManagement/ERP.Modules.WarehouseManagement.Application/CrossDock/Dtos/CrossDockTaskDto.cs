namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;

public sealed record CrossDockTaskDto(
    Guid Id,
    Guid WarehouseTaskId,
    Guid SourceBinId,
    Guid DestinationBinId,
    string Status,
    bool IsSourceBinConfirmed,
    bool IsItemConfirmed,
    bool IsDestinationBinConfirmed,
    string? ConfirmedLotNumber,
    string? ConfirmedBatchNumber,
    string? ConfirmedSerialNumbers,
    string? ExceptionReason,
    string? SourceReferenceType,
    Guid? SourceReferenceId,
    string? DemandReferenceType,
    Guid? DemandReferenceId,
    string? Remark);

public sealed record CrossDockHistoryEntryDto(Guid Id, string EventType, string Detail, DateTimeOffset OccurredAt, Guid? ActorId);
