using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreatePurchaseOrderFromSupplierQuotation;

namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreatePurchaseOrderFromSupplierQuotationRequest(
    Guid SupplierQuotationId,
    DateOnly ExpectedDeliveryDate,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreatePurchaseOrderFromSupplierQuotationLineInput> Lines);

public sealed record CreateManualPurchaseOrderRequest(
    Guid SupplierId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ExpectedDeliveryDate,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreateManualPurchaseOrderLineInput> Lines);

public sealed record RevisePurchaseOrderRequest(DateOnly NewExpectedDeliveryDate);
