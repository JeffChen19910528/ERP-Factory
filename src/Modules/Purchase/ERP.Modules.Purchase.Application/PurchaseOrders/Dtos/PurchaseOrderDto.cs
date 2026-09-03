namespace ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;

public sealed record PurchaseOrderLineDto(
    Guid Id,
    Guid? SourceSupplierQuotationLineId,
    Guid ProductId,
    Guid WarehouseId,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercentage,
    Guid? TaxProfileId,
    decimal LineTotal,
    decimal ReceivedQuantity,
    decimal OutstandingQuantity);

public sealed record PurchaseOrderDto(
    Guid Id,
    string Code,
    Guid? SourceSupplierQuotationId,
    Guid SupplierId,
    Guid BuyerId,
    string BuyerName,
    Guid? PreviousPurchaseOrderId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ExpectedDeliveryDate,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<PurchaseOrderLineDto> Lines);
