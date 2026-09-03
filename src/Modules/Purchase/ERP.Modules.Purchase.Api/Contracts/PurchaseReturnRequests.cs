using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CreatePurchaseReturn;

namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreatePurchaseReturnRequest(
    Guid GoodsReceiptId, string ReturnReason, DateOnly ReturnDate, string? Remark,
    IReadOnlyCollection<CreatePurchaseReturnLineInput> Lines);
