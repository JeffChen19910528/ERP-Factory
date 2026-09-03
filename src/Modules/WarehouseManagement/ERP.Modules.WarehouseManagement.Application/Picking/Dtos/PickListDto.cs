namespace ERP.Modules.WarehouseManagement.Application.Picking.Dtos;

public sealed record PickListLineDto(
    Guid Id,
    Guid ShipmentLineId,
    Guid ProductId,
    decimal RequestedQuantity,
    decimal PickedQuantity,
    Guid? SuggestedBinId,
    bool IsDirected,
    Guid WarehouseTaskId,
    string LineStatus,
    Guid? ConfirmedBinId,
    string? ConfirmedLotNumber,
    string? ConfirmedBatchNumber,
    string? ConfirmedSerialNumbers,
    string? ShortPickReason,
    string? ExceptionReason);

public sealed record PickListDto(
    Guid Id,
    Guid ShipmentId,
    Guid WarehouseId,
    string PickingStrategy,
    string Status,
    string? Remark,
    IReadOnlyCollection<PickListLineDto> Lines);
