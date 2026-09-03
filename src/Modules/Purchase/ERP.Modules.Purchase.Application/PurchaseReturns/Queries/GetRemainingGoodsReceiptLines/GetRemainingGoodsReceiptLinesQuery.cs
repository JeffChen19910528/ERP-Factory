using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Queries.GetRemainingGoodsReceiptLines;

public sealed record RemainingGoodsReceiptLineDto(
    Guid GoodsReceiptLineId, Guid ProductId, decimal ReceivedQuantity, decimal ReturnedQuantity, decimal RemainingQuantity);

public sealed record GetRemainingGoodsReceiptLinesQuery(Guid GoodsReceiptId) : IQuery<IReadOnlyCollection<RemainingGoodsReceiptLineDto>>;

/// <summary>
/// Backs the BA spec's `GET /api/v1/purchase/goods-receipts/{id}/remaining-return-lines` read endpoint - a
/// Receiver's view of how much of a Received Goods Receipt remains returnable (Partial Return / Multiple
/// Returns / Remaining Quantity). Read-only: nothing about running this query changes any Goods Receipt's
/// or Purchase Return's own state (CQRS). Mirrors GetRemainingPurchaseOrderLinesQueryHandler's exact shape,
/// one document further down the chain.
/// </summary>
public sealed class GetRemainingGoodsReceiptLinesQueryHandler(
    IGoodsReceiptRepository goodsReceiptRepository,
    IPurchaseReturnSearchReadStore purchaseReturnSearchReadStore,
    ICurrentUserContext currentUser) : IRequestHandler<GetRemainingGoodsReceiptLinesQuery, IReadOnlyCollection<RemainingGoodsReceiptLineDto>>
{
    public async Task<IReadOnlyCollection<RemainingGoodsReceiptLineDto>> Handle(
        GetRemainingGoodsReceiptLinesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);

        var lineIds = receipt.Lines.Select(l => l.Id).ToArray();
        var returnedByLineId = await purchaseReturnSearchReadStore.GetReturnedQuantityAsync(lineIds, cancellationToken);

        return receipt.Lines
            .Select(l =>
            {
                var returned = returnedByLineId.GetValueOrDefault(l.Id, 0m);
                return new RemainingGoodsReceiptLineDto(l.Id, l.ProductId, l.Quantity, returned, l.Quantity - returned);
            })
            .ToArray();
    }
}
