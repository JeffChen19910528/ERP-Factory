using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CreateGoodsReceipt;
using ERP.Modules.Purchase.Domain.GoodsReceipts;

namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreateGoodsReceiptRequest(
    Guid PurchaseOrderId, Guid ReceiverId, string ReceiverName, DateOnly ReceiptDate, string? Remark,
    IReadOnlyCollection<CreateGoodsReceiptLineInput> Lines);

public sealed record RecordGoodsReceiptInspectionRequest(GoodsReceiptInspectionStatus InspectionStatus);
