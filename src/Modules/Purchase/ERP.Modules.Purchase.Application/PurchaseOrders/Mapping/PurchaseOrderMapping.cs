using ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;
using PurchaseOrderEntity = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Mapping;

public static class PurchaseOrderMapping
{
    public static PurchaseOrderDto ToDto(this PurchaseOrderEntity order) => new(
        order.Id,
        order.Code,
        order.SourceSupplierQuotationId,
        order.SupplierId,
        order.BuyerId,
        order.BuyerName,
        order.PreviousPurchaseOrderId,
        order.CurrencyId,
        order.ExchangeRate,
        order.ExpectedDeliveryDate,
        order.Incoterms,
        order.PaymentTerms,
        order.Remark,
        order.Status.ToString(),
        order.WorkflowInstanceId,
        order.Lines.Select(l => new PurchaseOrderLineDto(
            l.Id, l.SourceSupplierQuotationLineId, l.ProductId, l.WarehouseId, l.Quantity, l.UnitPrice,
            l.DiscountPercentage, l.TaxProfileId, l.LineTotal, l.ReceivedQuantity, l.GetOutstandingQuantity())).ToArray());
}
