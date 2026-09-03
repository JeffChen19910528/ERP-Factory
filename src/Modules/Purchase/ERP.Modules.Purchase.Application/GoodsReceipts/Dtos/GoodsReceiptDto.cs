namespace ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;

public sealed record GoodsReceiptLineDto(
    Guid Id,
    Guid SourcePurchaseOrderLineId,
    Guid ProductId,
    Guid WarehouseId,
    decimal Quantity,
    string? LotNumber,
    string? BatchNumber,
    IReadOnlyCollection<string> SerialNumbers,
    string? Remark);

public sealed record GoodsReceiptDto(
    Guid Id,
    string Code,
    Guid PurchaseOrderId,
    Guid ReceiverId,
    string ReceiverName,
    DateOnly ReceiptDate,
    string InspectionStatus,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<GoodsReceiptLineDto> Lines);
