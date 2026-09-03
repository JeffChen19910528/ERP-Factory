using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Queries.GetRemainingPurchaseOrderLines;

public sealed record RemainingPurchaseOrderLineDto(
    Guid PurchaseOrderLineId, Guid ProductId, decimal OrderedQuantity, decimal ReceivedQuantity, decimal RemainingQuantity);

public sealed record GetRemainingPurchaseOrderLinesQuery(Guid PurchaseOrderId) : IQuery<IReadOnlyCollection<RemainingPurchaseOrderLineDto>>;

/// <summary>
/// Backs the BA spec's `GET /api/v1/purchase/purchase-orders/{id}/remaining-lines` read endpoint - a
/// Receiver's view of how much of an Approved Purchase Order remains to be received (Partial Receipt /
/// Multiple Receipts / Remaining Quantity). Read-only: nothing about running this query changes any
/// Purchase Order's or Goods Receipt's own state (CQRS). Mirrors
/// GetOutstandingSupplierQuotationLinesQueryHandler's exact shape, one document further down the chain.
/// </summary>
public sealed class GetRemainingPurchaseOrderLinesQueryHandler(
    IPurchaseOrderRepository purchaseOrderRepository,
    IGoodsReceiptSearchReadStore goodsReceiptSearchReadStore,
    ICurrentUserContext currentUser) : IRequestHandler<GetRemainingPurchaseOrderLinesQuery, IReadOnlyCollection<RemainingPurchaseOrderLineDto>>
{
    public async Task<IReadOnlyCollection<RemainingPurchaseOrderLineDto>> Handle(
        GetRemainingPurchaseOrderLinesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var order = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        order.EnsureBelongsToCompany(companyId);

        var lineIds = order.Lines.Select(l => l.Id).ToArray();
        var receivedByLineId = await goodsReceiptSearchReadStore.GetReceivedQuantityAsync(lineIds, cancellationToken);

        return order.Lines
            .Select(l =>
            {
                var received = receivedByLineId.GetValueOrDefault(l.Id, 0m);
                return new RemainingPurchaseOrderLineDto(l.Id, l.ProductId, l.Quantity, received, l.Quantity - received);
            })
            .ToArray();
    }
}
