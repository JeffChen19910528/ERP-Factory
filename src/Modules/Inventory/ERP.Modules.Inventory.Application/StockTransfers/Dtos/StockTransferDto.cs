namespace ERP.Modules.Inventory.Application.StockTransfers.Dtos;

public sealed record StockTransferLineDto(
    Guid Id,
    Guid ProductId,
    string? LotNumber,
    string? BatchNumber,
    string? SourceZoneCode,
    string? DestinationZoneCode,
    decimal Quantity,
    string? Remark);

public sealed record StockTransferDto(
    Guid Id,
    string Code,
    Guid SourceWarehouseId,
    Guid DestinationWarehouseId,
    string TransferReason,
    DateOnly TransferDate,
    Guid RequestedBy,
    string RequestedByName,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<StockTransferLineDto> Lines);
