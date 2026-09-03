namespace ERP.Modules.Inventory.Application.StockAdjustments.Dtos;

public sealed record StockAdjustmentLineDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    string? LotNumber,
    string? BatchNumber,
    string Direction,
    decimal Quantity,
    string? Remark);

public sealed record StockAdjustmentDto(
    Guid Id,
    string Code,
    string Reason,
    string? ReferenceDocumentType,
    Guid? ReferenceDocumentId,
    Guid RequestedBy,
    string RequestedByName,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<StockAdjustmentLineDto> Lines);
