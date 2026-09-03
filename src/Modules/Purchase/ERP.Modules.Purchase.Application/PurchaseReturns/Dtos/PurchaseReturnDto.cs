namespace ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;

public sealed record PurchaseReturnLineDto(
    Guid Id,
    Guid SourceGoodsReceiptLineId,
    Guid ProductId,
    Guid WarehouseId,
    decimal Quantity,
    string? LotNumber,
    string? BatchNumber,
    string? Remark);

public sealed record PurchaseReturnDto(
    Guid Id,
    string Code,
    Guid GoodsReceiptId,
    Guid PurchaseOrderId,
    Guid SupplierId,
    string ReturnReason,
    DateOnly ReturnDate,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<PurchaseReturnLineDto> Lines);
