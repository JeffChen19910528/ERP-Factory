namespace ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;

public sealed record PutAwayTaskDto(
    Guid Id,
    Guid WarehouseTaskId,
    string Strategy,
    Guid SuggestedBinId,
    bool IsDirected,
    string Status,
    Guid? ConfirmedBinId,
    bool IsItemConfirmed,
    string? ConfirmedLotNumber,
    string? ConfirmedBatchNumber,
    string? ConfirmedSerialNumbers,
    string? ExceptionReason);
