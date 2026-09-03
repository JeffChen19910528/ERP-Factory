namespace ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;

public sealed record SupplierQuotationLineDto(Guid Id, Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId, decimal LineTotal);

public sealed record SupplierQuotationDto(
    Guid Id,
    string Code,
    Guid RfqId,
    Guid SupplierId,
    Guid? PreviousSupplierQuotationId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ValidUntil,
    int DeliveryLeadTimeDays,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<SupplierQuotationLineDto> Lines);
